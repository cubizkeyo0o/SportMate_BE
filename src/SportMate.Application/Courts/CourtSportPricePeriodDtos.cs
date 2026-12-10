using SportMate.Domain.Entities;

namespace SportMate.Application.Courts;

/// <param name="DayOfWeek">0 = Sunday ... 6 = Saturday.</param>
/// <param name="StartsAt">Court-local time, "HH:mm", on the hour or half hour.</param>
/// <param name="EndsAt">Court-local time, "HH:mm", on the hour or half hour; later than <paramref name="StartsAt"/>.</param>
/// <param name="PricePerHour">Hourly price in the court-sport's currency for this range.</param>
public sealed record PricePeriodResponse(
    Guid Id,
    int DayOfWeek,
    string StartsAt,
    string EndsAt,
    decimal PricePerHour,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static PricePeriodResponse From(CourtSportPricePeriod period) =>
        new(
            period.Id,
            (int)period.DayOfWeek,
            CourtOperatingHourInputRules.Format(period.StartsAt),
            CourtOperatingHourInputRules.Format(period.EndsAt),
            period.PricePerHour,
            period.CreatedAtUtc,
            period.UpdatedAtUtc);
}

/// <summary>
/// Used to add a price period and, as a full replacement, to update one. Times are "HH:mm" on the hour or
/// half hour (00:00-23:30).
/// </summary>
public sealed record PricePeriodRequest(int? DayOfWeek, string? StartsAt, string? EndsAt, decimal? PricePerHour);

/// <summary>
/// A price period as shown to anyone browsing courts.
/// </summary>
public sealed record DiscoveredPricePeriodResponse(int DayOfWeek, string StartsAt, string EndsAt, decimal PricePerHour);
