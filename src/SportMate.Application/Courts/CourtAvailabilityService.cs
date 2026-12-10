using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SportMate.Application.Bookings;
using SportMate.Application.Common;
using SportMate.Application.Sports;
using SportMate.Domain.Entities;
using SportMate.Domain.Enums;

namespace SportMate.Application.Courts;

/// <summary>
/// The slot grid used to pick a booking: for one sport and one day, every Active court offering the sport with
/// the state and price of each 30-minute slot (docs/BUSINESS_RULES.md section 11.10). Read-only: expired holds
/// are treated as free but are not cancelled here.
/// </summary>
public sealed class CourtAvailabilityService(IApplicationDbContext db, TimeProvider timeProvider, BookingOptions options)
{
    private const string DateFormat = "yyyy-MM-dd";

    public async Task<CourtAvailabilityResponse> GetAsync(
        Guid? sportId,
        string? date,
        CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        if (sportId is null)
        {
            errors.Add("sport_id", "Sport is required.");
        }

        DateOnly day = default;
        if (string.IsNullOrEmpty(date))
        {
            errors.Add("date", "Date is required.");
        }
        else if (!DateOnly.TryParseExact(date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
        {
            errors.Add("date", "Date must be in yyyy-MM-dd format.");
        }

        errors.ThrowIfAny();

        var sport = await db.Sports
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sportId && s.IsActive, cancellationToken)
            ?? throw new NotFoundException("Sport not found.");

        var courtSports = await db.CourtSports
            .AsNoTracking()
            .Include(cs => cs.Court)
            .Include(cs => cs.PricePeriods)
            .Where(cs => cs.SportId == sport.Id && cs.IsActive && cs.Court.Status == CourtStatus.Active)
            .ToListAsync(cancellationToken);
        var courtIds = courtSports.Select(cs => cs.CourtId).ToList();

        var hours = await db.CourtOperatingHours
            .AsNoTracking()
            .Where(h => courtIds.Contains(h.CourtId))
            .ToListAsync(cancellationToken);

        // Wide enough for the requested local day in any time zone (UTC-12 to UTC+14).
        var windowStart = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddDays(-1);
        var windowEnd = windowStart.AddDays(3);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var holdCutoff = now - options.HoldDuration;
        var bookings = await db.Bookings
            .AsNoTracking()
            .Where(b => courtIds.Contains(b.CourtId)
                        && b.StartsAtUtc < windowEnd
                        && b.EndsAtUtc > windowStart
                        && (b.Status == BookingStatus.Confirmed
                            || (b.Status == BookingStatus.Pending && b.CreatedAtUtc > holdCutoff)))
            .Select(b => new { b.CourtId, b.StartsAtUtc, b.EndsAtUtc })
            .ToListAsync(cancellationToken);

        var courts = courtSports
            .OrderBy(cs => cs.Court.Name)
            .ThenBy(cs => cs.CourtId)
            .Select(cs =>
            {
                var court = cs.Court;
                var courtBookings = bookings
                    .Where(b => b.CourtId == court.Id)
                    .Select(b => (b.StartsAtUtc, b.EndsAtUtc))
                    .ToList();
                var periodsOfDay = hours.Where(h => h.CourtId == court.Id && h.DayOfWeek == day.DayOfWeek).ToList();
                var pricesOfDay = cs.PricePeriods.Where(p => p.DayOfWeek == day.DayOfWeek).ToList();
                return new CourtSlotsResponse(
                    new DiscoveredCourtResponse(
                        court.Id, court.Name, court.Description, court.Address, court.City,
                        court.Latitude, court.Longitude, court.TimeZoneId, court.Status),
                    cs.Id,
                    cs.Currency,
                    Slots(court, day, periodsOfDay, cs.PricePerHour, pricesOfDay, courtBookings, now));
            })
            .ToList();

        return new CourtAvailabilityResponse(
            day.ToString(DateFormat, CultureInfo.InvariantCulture),
            new SportResponse(sport.Id, sport.Name, sport.Slug),
            BookingSlots.SlotMinutes,
            courts);
    }

    /// <summary>
    /// Slots from the day's earliest opening to its latest closing time. A slot on a local time that a
    /// daylight-saving change skips or repeats is left out, since it cannot be booked (section 11.5).
    /// </summary>
    private static IReadOnlyList<SlotResponse> Slots(
        Court court,
        DateOnly day,
        IReadOnlyList<CourtOperatingHour> periodsOfDay,
        decimal defaultPricePerHour,
        IReadOnlyList<CourtSportPricePeriod> pricesOfDay,
        IReadOnlyList<(DateTime Start, DateTime End)> bookings,
        DateTime now)
    {
        if (periodsOfDay.Count == 0 || !TimeZoneInfo.TryFindSystemTimeZoneById(court.TimeZoneId, out var zone))
        {
            return [];
        }

        var first = FloorToSlot(periodsOfDay.Min(h => h.OpensAt));
        var last = periodsOfDay.Max(h => h.ClosesAt);
        var slots = new List<SlotResponse>();
        foreach (var (start, end) in BookingSlots.Between(first, last))
        {
            var localStart = day.ToDateTime(start);
            var localEnd = day.ToDateTime(end);
            if (zone.IsInvalidTime(localStart) || zone.IsInvalidTime(localEnd)
                || zone.IsAmbiguousTime(localStart) || zone.IsAmbiguousTime(localEnd))
            {
                continue;
            }

            var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, zone);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(localEnd, zone);
            var status = startUtc <= now || !CourtOperatingHour.Covers(periodsOfDay, start, end)
                ? SlotStatus.Unavailable
                : bookings.Any(b => b.Start < endUtc && b.End > startUtc)
                    ? SlotStatus.Booked
                    : SlotStatus.Free;

            slots.Add(new SlotResponse(
                CourtOperatingHourInputRules.Format(start),
                CourtOperatingHourInputRules.Format(end),
                startUtc,
                endUtc,
                status,
                BookingSlots.PricePerHourAt(defaultPricePerHour, pricesOfDay, start, end)));
        }

        return slots;
    }

    // Operating hours saved before the 30-minute rule may start off a boundary; the slot containing it is shown.
    private static TimeOnly FloorToSlot(TimeOnly time) =>
        new(time.Ticks - time.Ticks % BookingSlots.SlotLength.Ticks);
}
