using Microsoft.EntityFrameworkCore;
using SportMate.Application.Common;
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
public sealed class CourtDiscoveryService(IApplicationDbContext db)
{
    /// <summary>
    /// All Active venues, ordered by name. Without a sport filter a venue is listed even if it has no court
    /// units or hours yet; with <paramref name="sportId"/> only venues with a bookable court unit of that sport
    /// (active court unit of an active sport) are listed.
    /// </summary>
    public async Task<IReadOnlyList<DiscoveredCourtResponse>> ListAsync(
        Guid? sportId,
        CancellationToken cancellationToken)
    {
        var courts = await db.Courts
            .AsNoTracking()
            .Where(c => c.Status == CourtStatus.Active)
            .Where(c => sportId == null
                        || c.CourtUnits.Any(cu => cu.SportId == sportId && cu.IsActive && cu.Sport.IsActive))
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        var sports = await SportsOfAsync(db, courts.Select(c => c.Id).ToList(), cancellationToken);
        return courts.Select(c => ToResponse(c, sports)).ToList();
    }

    public async Task<DiscoveredCourtResponse> GetAsync(Guid courtId, CancellationToken cancellationToken)
    {
        var court = await FindActiveAsync(db, courtId, cancellationToken);
        return ToResponse(court, await SportsOfAsync(db, [court.Id], cancellationToken));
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
                    .ToList()))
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

    internal static DiscoveredCourtResponse ToResponse(Court court, ILookup<Guid, SportResponse> sports) =>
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
            sports[court.Id].ToList());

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
