using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SportMate.Application.Bookings;
using SportMate.Application.Common;
using SportMate.Application.Media;
using SportMate.Application.Sports;
using SportMate.Domain.Entities;
using SportMate.Domain.Enums;

namespace SportMate.Application.Courts;

/// <summary>
/// Read-only browsing of venues and their court units for every authenticated user (docs/BUSINESS_RULES.md
/// section 2.1). Only Active venues exist here: an inactive or unknown venue is reported as not found.
/// Management reads, which also see inactive data and management fields, stay in <see cref="CourtService"/>,
/// <see cref="CourtUnitService"/> and <see cref="CourtOperatingHourService"/>.
/// </summary>
public sealed class CourtDiscoveryService(
    IApplicationDbContext db,
    TimeProvider timeProvider,
    BookingOptions bookingOptions)
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Active venues, ordered by name. Without filters a venue is listed even if it has no court units or hours
    /// yet. With a sport only venues with a bookable court unit of that sport (active court unit of an active
    /// sport) are listed; with a search text only venues whose name contains it; with a day and time only venues
    /// where such a court unit can still be booked for that whole time (section 2.1).
    /// </summary>
    public async Task<IReadOnlyList<DiscoveredCourtResponse>> ListAsync(
        CourtSearch search,
        CancellationToken cancellationToken)
    {
        var (text, time) = Validate(search);
        var sportId = search.SportId;
        var query = db.Courts
            .AsNoTracking()
            .Where(c => c.Status == CourtStatus.Active)
            .Where(c => sportId == null
                        || c.CourtUnits.Any(cu => cu.SportId == sportId && cu.IsActive && cu.Sport.IsActive));
        if (text is not null)
        {
            var pattern = SearchText.ContainsPattern(text);
            query = query.Where(c => EF.Functions.Like(c.Name, pattern, SearchText.Escape));
        }

        var courts = await query
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        if (time is { } wanted)
        {
            courts = await FreeAtAsync(courts, sportId, wanted, cancellationToken);
        }

        var ids = courts.Select(c => c.Id).ToList();
        var sports = await SportsOfAsync(db, ids, cancellationToken);
        var media = await VenueMediaOfAsync(db, ids, cancellationToken);
        return courts.Select(c => ToResponse(c, sports, media)).ToList();
    }

    /// <summary>
    /// The venues where at least one bookable court unit (of the sport, when given) can be booked for the whole
    /// local time: it starts in the future, the operating hours cover it, it is a real local time (not skipped or
    /// repeated by a daylight-saving change) and no confirmed booking or running hold overlaps it.
    /// </summary>
    private async Task<List<Court>> FreeAtAsync(
        List<Court> courts,
        Guid? sportId,
        (DateOnly Day, TimeOnly StartsAt, TimeOnly EndsAt) time,
        CancellationToken cancellationToken)
    {
        var courtIds = courts.Select(c => c.Id).ToList();
        var units = await db.CourtUnits
            .AsNoTracking()
            .Where(cu => courtIds.Contains(cu.CourtId) && cu.IsActive && cu.Sport.IsActive
                         && (sportId == null || cu.SportId == sportId))
            .Select(cu => new { cu.Id, cu.CourtId })
            .ToListAsync(cancellationToken);
        var unitIds = units.Select(u => u.Id).ToList();

        var dayOfWeek = time.Day.DayOfWeek;
        var hours = (await db.CourtOperatingHours
                .AsNoTracking()
                .Where(h => courtIds.Contains(h.CourtId) && h.DayOfWeek == dayOfWeek)
                .ToListAsync(cancellationToken))
            .ToLookup(h => h.CourtId);

        // Wide enough for the local day in any time zone (UTC-12 to UTC+14).
        var windowStart = time.Day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddDays(-1);
        var windowEnd = windowStart.AddDays(3);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var holdCutoff = now - bookingOptions.HoldDuration;
        var bookings = (await db.Bookings
                .AsNoTracking()
                .Where(b => unitIds.Contains(b.CourtUnitId)
                            && b.StartsAtUtc < windowEnd
                            && b.EndsAtUtc > windowStart
                            && (b.Status == BookingStatus.Confirmed
                                || (b.Status == BookingStatus.Pending && b.CreatedAtUtc > holdCutoff)))
                .Select(b => new { b.CourtUnitId, b.StartsAtUtc, b.EndsAtUtc })
                .ToListAsync(cancellationToken))
            .ToLookup(b => b.CourtUnitId);
        var unitsByCourt = units.ToLookup(u => u.CourtId, u => u.Id);

        var localStart = time.Day.ToDateTime(time.StartsAt);
        var localEnd = time.Day.ToDateTime(time.EndsAt);
        return courts
            .Where(court =>
            {
                if (!TimeZoneInfo.TryFindSystemTimeZoneById(court.TimeZoneId, out var zone)
                    || zone.IsInvalidTime(localStart) || zone.IsInvalidTime(localEnd)
                    || zone.IsAmbiguousTime(localStart) || zone.IsAmbiguousTime(localEnd))
                {
                    return false;
                }

                var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, zone);
                var endUtc = TimeZoneInfo.ConvertTimeToUtc(localEnd, zone);
                if (startUtc <= now
                    || endUtc - startUtc != localEnd - localStart
                    || !CourtOperatingHour.Covers(hours[court.Id], time.StartsAt, time.EndsAt))
                {
                    return false;
                }

                return unitsByCourt[court.Id].Any(unitId =>
                    !bookings[unitId].Any(b => b.StartsAtUtc < endUtc && b.EndsAtUtc > startUtc));
            })
            .ToList();
    }

    private static (string? Text, (DateOnly, TimeOnly, TimeOnly)? Time) Validate(CourtSearch search)
    {
        var errors = new ValidationErrors();
        var text = SearchText.Normalize(search.Query, "q", errors);
        if (string.IsNullOrEmpty(search.Date) && string.IsNullOrEmpty(search.StartsAt) && string.IsNullOrEmpty(search.EndsAt))
        {
            errors.ThrowIfAny();
            return (text, null);
        }

        DateOnly day = default;
        if (string.IsNullOrEmpty(search.Date))
        {
            errors.Add("date", "Date is required with a time.");
        }
        else if (!DateOnly.TryParseExact(search.Date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
        {
            errors.Add("date", "Date must be in yyyy-MM-dd format.");
        }

        var startsAt = CourtOperatingHourInputRules.SlotTime(search.StartsAt, "starts_at", "Start time", errors);
        var endsAt = CourtOperatingHourInputRules.SlotTime(search.EndsAt, "ends_at", "End time", errors);
        if (startsAt is not null && endsAt is not null && endsAt <= startsAt)
        {
            errors.Add("ends_at", "End time must be after the start time.");
        }

        errors.ThrowIfAny();
        return (text, (day, startsAt!.Value, endsAt!.Value));
    }

    public async Task<DiscoveredCourtResponse> GetAsync(Guid courtId, CancellationToken cancellationToken)
    {
        var court = await FindActiveAsync(db, courtId, cancellationToken);
        return ToResponse(
            court,
            await SportsOfAsync(db, [court.Id], cancellationToken),
            await VenueMediaOfAsync(db, [court.Id], cancellationToken));
    }

    /// <summary>
    /// The venue's bookable court units (active, of an active sport), by name.
    /// </summary>
    public async Task<IReadOnlyList<DiscoveredCourtUnitResponse>> ListUnitsAsync(
        Guid courtId,
        CancellationToken cancellationToken)
    {
        await FindActiveAsync(db, courtId, cancellationToken);

        var courtUnits = await db.CourtUnits
            .AsNoTracking()
            .Include(cu => cu.Sport)
            .Include(cu => cu.PricePeriods)
            .Where(cu => cu.CourtId == courtId && cu.IsActive && cu.Sport.IsActive)
            .ToListAsync(cancellationToken);
        var unitIds = courtUnits.Select(cu => (Guid?)cu.Id).ToList();
        var media = (await db.CourtMedia
                .AsNoTracking()
                .Where(m => m.CourtId == courtId && unitIds.Contains(m.CourtUnitId))
                .ToListAsync(cancellationToken))
            .OrderBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAtUtc)
            .ThenBy(m => m.Id)
            .ToLookup(m => m.CourtUnitId!.Value, MediaResponse.From);

        return courtUnits
            .OrderBy(cu => cu.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(cu => cu.Id)
            .Select(cu => new DiscoveredCourtUnitResponse(
                cu.Id,
                cu.Name,
                new SportResponse(cu.Sport.Id, cu.Sport.Name, cu.Sport.Slug),
                cu.PricePerHour,
                cu.Currency,
                cu.PricePeriods
                    .OrderBy(p => p.DayOfWeek)
                    .ThenBy(p => p.StartsAt)
                    .Select(p => new DiscoveredPricePeriodResponse(
                        (int)p.DayOfWeek,
                        CourtOperatingHourInputRules.Format(p.StartsAt),
                        CourtOperatingHourInputRules.Format(p.EndsAt),
                        p.PricePerHour))
                    .ToList(),
                media[cu.Id].ToList()))
            .ToList();
    }

    /// <summary>
    /// The venue's weekly periods in its local time, as configured, ordered by day then opening time.
    /// </summary>
    public async Task<IReadOnlyList<DiscoveredOperatingHourResponse>> ListOperatingHoursAsync(
        Guid courtId,
        CancellationToken cancellationToken)
    {
        await FindActiveAsync(db, courtId, cancellationToken);

        var hours = await db.CourtOperatingHours
            .AsNoTracking()
            .Where(h => h.CourtId == courtId)
            .Select(h => new { h.DayOfWeek, h.OpensAt, h.ClosesAt })
            .ToListAsync(cancellationToken);

        return hours
            .OrderBy(h => h.DayOfWeek)
            .ThenBy(h => h.OpensAt)
            .Select(h => new DiscoveredOperatingHourResponse(
                (int)h.DayOfWeek,
                CourtOperatingHourInputRules.Format(h.OpensAt),
                CourtOperatingHourInputRules.Format(h.ClosesAt)))
            .ToList();
    }

    /// <summary>
    /// The Active venue, or 404 with the same message for inactive and unknown venues, so discovery does not
    /// reveal that an inactive venue exists.
    /// </summary>
    internal static async Task<Court> FindActiveAsync(
        IApplicationDbContext db,
        Guid courtId,
        CancellationToken cancellationToken) =>
        await db.Courts
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courtId && c.Status == CourtStatus.Active, cancellationToken)
        ?? throw new NotFoundException("Court not found.");

    internal static DiscoveredCourtResponse ToResponse(
        Court court,
        ILookup<Guid, SportResponse> sports,
        ILookup<Guid, MediaResponse> media) =>
        new(
            court.Id,
            court.Name,
            court.Description,
            court.Address,
            court.City,
            court.Latitude,
            court.Longitude,
            court.TimeZoneId,
            court.Status,
            sports[court.Id].ToList(),
            media[court.Id].ToList());

    /// <summary>
    /// The photos and videos of each venue as a whole (not of its court units), in order.
    /// </summary>
    internal static async Task<ILookup<Guid, MediaResponse>> VenueMediaOfAsync(
        IApplicationDbContext db,
        IReadOnlyCollection<Guid> courtIds,
        CancellationToken cancellationToken)
    {
        var media = await db.CourtMedia
            .AsNoTracking()
            .Where(m => courtIds.Contains(m.CourtId) && m.CourtUnitId == null)
            .ToListAsync(cancellationToken);
        return media
            .OrderBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAtUtc)
            .ThenBy(m => m.Id)
            .ToLookup(m => m.CourtId, MediaResponse.From);
    }

    /// <summary>
    /// Distinct sports of the bookable court units of each venue, by sport name.
    /// </summary>
    internal static async Task<ILookup<Guid, SportResponse>> SportsOfAsync(
        IApplicationDbContext db,
        IReadOnlyCollection<Guid> courtIds,
        CancellationToken cancellationToken)
    {
        var rows = await db.CourtUnits
            .AsNoTracking()
            .Where(cu => courtIds.Contains(cu.CourtId) && cu.IsActive && cu.Sport.IsActive)
            .Select(cu => new { cu.CourtId, cu.Sport.Id, cu.Sport.Name, cu.Sport.Slug })
            .Distinct()
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .ToLookup(r => r.CourtId, r => new SportResponse(r.Id, r.Name, r.Slug));
    }
}
