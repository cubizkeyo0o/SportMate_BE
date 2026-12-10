using Microsoft.EntityFrameworkCore;
using SportMate.Application.Common;
using SportMate.Domain.Entities;
using SportMate.Domain.Enums;

namespace SportMate.Application.Courts;

/// <summary>
/// The court units of a venue (docs/BUSINESS_RULES.md section 9). Managed by Admin or the venue's assigned
/// CourtOwner (<see cref="CourtAccess"/>). Court units are identified by their id within the venue and are
/// never hard-deleted.
/// </summary>
public sealed class CourtUnitService(IApplicationDbContext db, TimeProvider timeProvider)
{
    /// <summary>
    /// Every court unit of the venue, active or not, ordered by name.
    /// </summary>
    public async Task<IReadOnlyList<CourtUnitResponse>> ListAsync(
        Guid courtId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);

        var rows = await db.CourtUnits
            .AsNoTracking()
            .Where(cu => cu.CourtId == courtId)
            .Select(cu => new { CourtUnit = cu, cu.Sport })
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(r => r.CourtUnit.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.CourtUnit.Id)
            .Select(r => CourtUnitResponse.From(r.CourtUnit, r.Sport))
            .ToList();
    }

    public async Task<CourtUnitResponse> AddAsync(
        Guid courtId,
        Guid actorId,
        UserRole actorRole,
        AddCourtUnitRequest request,
        CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);

        var errors = new ValidationErrors();
        var name = CourtUnitInputRules.Name(request.Name, errors);
        if (request.SportId is null)
        {
            errors.Add("sport_id", "Sport is required.");
        }

        var price = CourtUnitInputRules.PricePerHour(request.PricePerHour, errors);
        var currency = CourtUnitInputRules.Currency(request.Currency, errors);
        errors.ThrowIfAny();

        var sportId = request.SportId!.Value;
        var sport = await db.Sports.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sportId, cancellationToken)
            ?? throw new NotFoundException("Sport not found.");

        if (!sport.IsActive)
        {
            errors.Add("sport_id", "This sport is no longer available for new court configurations.");
            errors.ThrowIfAny();
        }

        await EnsureNameFreeAsync(courtId, null, name, cancellationToken);

        var courtUnit = new CourtUnit(courtId, name, sportId, price, currency, timeProvider.GetUtcNow().UtcDateTime);
        db.CourtUnits.Add(courtUnit);
        await SaveAsync(cancellationToken);
        return CourtUnitResponse.From(courtUnit, sport);
    }

    /// <summary>
    /// Replaces name, price, currency and active state; the sport cannot change. Reactivating is rejected while
    /// the sport is inactive; deactivating and the other changes are always allowed.
    /// </summary>
    public async Task<CourtUnitResponse> UpdateAsync(
        Guid courtId,
        Guid courtUnitId,
        Guid actorId,
        UserRole actorRole,
        UpdateCourtUnitRequest request,
        CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);

        var courtUnit = await db.CourtUnits
            .Include(cu => cu.Sport)
            .FirstOrDefaultAsync(cu => cu.Id == courtUnitId && cu.CourtId == courtId, cancellationToken)
            ?? throw CourtUnitNotFound();

        var errors = new ValidationErrors();
        var name = CourtUnitInputRules.Name(request.Name, errors);
        var price = CourtUnitInputRules.PricePerHour(request.PricePerHour, errors);
        var currency = CourtUnitInputRules.Currency(request.Currency, errors);
        var isActive = CourtUnitInputRules.IsActive(request.IsActive, errors);
        if (isActive && !courtUnit.IsActive && !courtUnit.Sport.IsActive)
        {
            errors.Add("is_active", "The sport is inactive, so this court cannot be reactivated.");
        }

        errors.ThrowIfAny();
        await EnsureNameFreeAsync(courtId, courtUnitId, name, cancellationToken);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        courtUnit.Rename(name, utcNow);
        courtUnit.ChangePrice(price, currency, utcNow);
        courtUnit.SetActive(isActive, utcNow);
        await SaveAsync(cancellationToken);
        return CourtUnitResponse.From(courtUnit, courtUnit.Sport);
    }

    /// <summary>
    /// Removing a court unit only deactivates it; the row and its bookings stay. Idempotent: an inactive or
    /// missing court unit also succeeds.
    /// </summary>
    public async Task DeactivateAsync(
        Guid courtId,
        Guid courtUnitId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);

        var courtUnit = await db.CourtUnits
            .FirstOrDefaultAsync(cu => cu.Id == courtUnitId && cu.CourtId == courtId, cancellationToken);
        if (courtUnit is null)
        {
            return;
        }

        courtUnit.SetActive(false, timeProvider.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancellationToken);
    }

    internal static NotFoundException CourtUnitNotFound() => new("This venue has no such court.");

    /// <summary>
    /// Names are unique per venue, ignoring case, among active and inactive court units.
    /// </summary>
    private async Task EnsureNameFreeAsync(
        Guid courtId,
        Guid? excludedCourtUnitId,
        string name,
        CancellationToken cancellationToken)
    {
        var lowered = name.ToLowerInvariant();
        if (await db.CourtUnits.AnyAsync(
                cu => cu.CourtId == courtId && cu.Id != excludedCourtUnitId && cu.Name.ToLower() == lowered,
                cancellationToken))
        {
            throw new ConflictException("This venue already has a court with this name.");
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
            // A concurrent request took the same name first; the unique index rejected ours.
            throw new ConflictException("This venue already has a court with this name.");
        }
    }
}
