using SportMate.Application.Sports;
using SportMate.Domain.Entities;

namespace SportMate.Application.Courts;

/// <summary>
/// A court unit of a venue, for its managers. <c>Sport.IsActive</c> is the sport's own state;
/// <paramref name="IsActive"/> is whether the court unit currently takes bookings.
/// <paramref name="PricePerHour"/> is the default price for one hour (section 9.2).
/// </summary>
public sealed record CourtUnitResponse(
    Guid Id,
    string Name,
    SportSummaryResponse Sport,
    decimal PricePerHour,
    string Currency,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static CourtUnitResponse From(CourtUnit courtUnit, Sport sport) =>
        new(
            courtUnit.Id,
            courtUnit.Name,
            new SportSummaryResponse(sport.Id, sport.Name, sport.Slug, sport.IsActive),
            courtUnit.PricePerHour,
            courtUnit.Currency,
            courtUnit.IsActive,
            courtUnit.CreatedAtUtc,
            courtUnit.UpdatedAtUtc);
}

/// <summary>
/// Adds a court unit to a venue. The sport must be active and cannot be changed later; the court unit starts
/// active.
/// </summary>
public sealed record AddCourtUnitRequest(string? Name, Guid? SportId, decimal? PricePerHour, string? Currency);

/// <summary>
/// Full replacement of the editable fields (the sport is fixed). <paramref name="IsActive"/> cannot become true
/// while the sport itself is inactive.
/// </summary>
public sealed record UpdateCourtUnitRequest(string? Name, decimal? PricePerHour, string? Currency, bool? IsActive);
