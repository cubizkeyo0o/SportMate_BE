using Microsoft.EntityFrameworkCore;
using SportMate.Application.Common;
using SportMate.Domain.Entities;
using SportMate.Domain.Enums;

namespace SportMate.Application.Courts;

/// <summary>
/// Time-of-week prices of one court-sport (docs/BUSINESS_RULES.md section 9.3). Managed by Admin or the court's
/// assigned CourtOwner (<see cref="CourtAccess"/>). The court-sport is identified by (court, sport), like in
/// <see cref="CourtSportService"/>. Periods of the same day must not overlap; touching periods are fine.
/// </summary>
public sealed class CourtSportPricePeriodService(IApplicationDbContext db, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<PricePeriodResponse>> ListAsync(
        Guid courtId,
        Guid sportId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        var courtSportId = await FindCourtSportAsync(courtId, sportId, actorId, actorRole, cancellationToken);

        var periods = await db.CourtSportPricePeriods
            .AsNoTracking()
            .Where(p => p.CourtSportId == courtSportId)
            .ToListAsync(cancellationToken);

        return periods
            .OrderBy(p => p.DayOfWeek)
            .ThenBy(p => p.StartsAt)
            .Select(PricePeriodResponse.From)
            .ToList();
    }

    public async Task<PricePeriodResponse> AddAsync(
        Guid courtId,
        Guid sportId,
        Guid actorId,
        UserRole actorRole,
        PricePeriodRequest request,
        CancellationToken cancellationToken)
    {
        var courtSportId = await FindCourtSportAsync(courtId, sportId, actorId, actorRole, cancellationToken);
        var (day, startsAt, endsAt, price) = Validate(request);
        await EnsureNoOverlapAsync(courtSportId, null, day, startsAt, endsAt, cancellationToken);

        var period = new CourtSportPricePeriod(
            courtSportId, day, startsAt, endsAt, price, timeProvider.GetUtcNow().UtcDateTime);
        db.CourtSportPricePeriods.Add(period);
        await SaveAsync(cancellationToken);
        return PricePeriodResponse.From(period);
    }

    public async Task<PricePeriodResponse> UpdateAsync(
        Guid courtId,
        Guid sportId,
        Guid periodId,
        Guid actorId,
        UserRole actorRole,
        PricePeriodRequest request,
        CancellationToken cancellationToken)
    {
        var courtSportId = await FindCourtSportAsync(courtId, sportId, actorId, actorRole, cancellationToken);
        var period = await FindAsync(courtSportId, periodId, cancellationToken);
        var (day, startsAt, endsAt, price) = Validate(request);
        await EnsureNoOverlapAsync(courtSportId, periodId, day, startsAt, endsAt, cancellationToken);

        period.Change(day, startsAt, endsAt, price, timeProvider.GetUtcNow().UtcDateTime);
        await SaveAsync(cancellationToken);
        return PricePeriodResponse.From(period);
    }

    /// <summary>
    /// Price periods are configuration, not history, so they are deleted outright.
    /// </summary>
    public async Task DeleteAsync(
        Guid courtId,
        Guid sportId,
        Guid periodId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        var courtSportId = await FindCourtSportAsync(courtId, sportId, actorId, actorRole, cancellationToken);
        var period = await FindAsync(courtSportId, periodId, cancellationToken);
        db.CourtSportPricePeriods.Remove(period);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// 404 if the court does not exist, 403 if the caller may not manage it, 404 if the court has never had
    /// the sport. Prices of an inactive court-sport can still be configured.
    /// </summary>
    private async Task<Guid> FindCourtSportAsync(
        Guid courtId,
        Guid sportId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);
        return await db.CourtSports
            .Where(cs => cs.CourtId == courtId && cs.SportId == sportId)
            .Select(cs => (Guid?)cs.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("This court does not have this sport.");
    }

    private async Task<CourtSportPricePeriod> FindAsync(Guid courtSportId, Guid periodId, CancellationToken cancellationToken) =>
        await db.CourtSportPricePeriods
            .FirstOrDefaultAsync(p => p.Id == periodId && p.CourtSportId == courtSportId, cancellationToken)
        ?? throw new NotFoundException("Price period not found.");

    private static (DayOfWeek Day, TimeOnly StartsAt, TimeOnly EndsAt, decimal Price) Validate(PricePeriodRequest request)
    {
        var errors = new ValidationErrors();
        var day = CourtOperatingHourInputRules.DayOfWeek(request.DayOfWeek, errors);
        var startsAt = CourtOperatingHourInputRules.SlotTime(request.StartsAt, "starts_at", "Start time", errors);
        var endsAt = CourtOperatingHourInputRules.SlotTime(request.EndsAt, "ends_at", "End time", errors);
        if (startsAt is not null && endsAt is not null && startsAt >= endsAt)
        {
            errors.Add("ends_at", "End time must be later than start time; a period cannot cross midnight.");
        }

        var price = CourtSportInputRules.PricePerHour(request.PricePerHour, errors);
        errors.ThrowIfAny();
        return (day, startsAt!.Value, endsAt!.Value, price);
    }

    private async Task EnsureNoOverlapAsync(
        Guid courtSportId,
        Guid? excludedPeriodId,
        DayOfWeek day,
        TimeOnly startsAt,
        TimeOnly endsAt,
        CancellationToken cancellationToken)
    {
        var sameDay = await db.CourtSportPricePeriods
            .AsNoTracking()
            .Where(p => p.CourtSportId == courtSportId && p.DayOfWeek == day && p.Id != excludedPeriodId)
            .ToListAsync(cancellationToken);

        var clash = sameDay.OrderBy(p => p.StartsAt).FirstOrDefault(p => p.Overlaps(day, startsAt, endsAt));
        if (clash is not null)
        {
            var errors = new ValidationErrors();
            errors.Add(
                "starts_at",
                $"This period overlaps the existing price period {CourtOperatingHourInputRules.Format(clash.StartsAt)}-"
                + $"{CourtOperatingHourInputRules.Format(clash.EndsAt)} on the same day.");
            errors.ThrowIfAny();
        }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent request saved a period with the same start time; the unique index rejected ours.
            throw new ConflictException("The price periods were changed by another request. Please retry.");
        }
    }
}
