using SportMate.Domain.Common;

namespace SportMate.Domain.Entities;

/// <summary>
/// The hourly price of a court-sport for one recurring weekly time range, in the court's local time
/// (<see cref="Court.TimeZoneId"/>). Hours of the week that no period covers use the court-sport's default
/// <see cref="CourtSport.PricePerHour"/>. Periods of one court-sport on the same day must not overlap; they may
/// touch. Times are on the hour or half hour (<see cref="BookingSlots"/>), cannot close at 24:00 and cannot
/// cross midnight. The currency is the court-sport's. This is configuration, not history, so periods may be
/// deleted; bookings keep the price calculated when they were made.
/// </summary>
public sealed class CourtSportPricePeriod : Entity
{
    private CourtSportPricePeriod()
    {
    }

    public CourtSportPricePeriod(
        Guid courtSportId,
        DayOfWeek dayOfWeek,
        TimeOnly startsAt,
        TimeOnly endsAt,
        decimal pricePerHour,
        DateTime utcNow)
    {
        EnsureValid(dayOfWeek, startsAt, endsAt);
        CourtSportId = courtSportId;
        DayOfWeek = dayOfWeek;
        StartsAt = startsAt;
        EndsAt = endsAt;
        PricePerHour = Guard.Money(pricePerHour, nameof(pricePerHour), allowZero: true);
        CreatedAtUtc = Guard.Utc(utcNow, nameof(utcNow));
        UpdatedAtUtc = utcNow;
    }

    public Guid CourtSportId { get; private set; }

    public CourtSport CourtSport { get; private set; } = null!;

    public DayOfWeek DayOfWeek { get; private set; }

    public TimeOnly StartsAt { get; private set; }

    public TimeOnly EndsAt { get; private set; }

    public decimal PricePerHour { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Half-open intervals on the same day: touching periods do not overlap.
    /// </summary>
    public bool Overlaps(DayOfWeek dayOfWeek, TimeOnly startsAt, TimeOnly endsAt) =>
        DayOfWeek == dayOfWeek && StartsAt < endsAt && EndsAt > startsAt;

    /// <summary>
    /// Whether the whole slot <paramref name="from"/>-<paramref name="to"/> lies inside this period.
    /// </summary>
    public bool Contains(TimeOnly from, TimeOnly to) => StartsAt <= from && to <= EndsAt;

    /// <summary>
    /// Replaces the period. Callers must check it does not overlap the court-sport's other periods.
    /// Setting the current values is a no-op.
    /// </summary>
    public void Change(DayOfWeek dayOfWeek, TimeOnly startsAt, TimeOnly endsAt, decimal pricePerHour, DateTime utcNow)
    {
        EnsureValid(dayOfWeek, startsAt, endsAt);
        pricePerHour = Guard.Money(pricePerHour, nameof(pricePerHour), allowZero: true);
        Guard.Utc(utcNow, nameof(utcNow));
        if (dayOfWeek == DayOfWeek && startsAt == StartsAt && endsAt == EndsAt && pricePerHour == PricePerHour)
        {
            return;
        }

        DayOfWeek = dayOfWeek;
        StartsAt = startsAt;
        EndsAt = endsAt;
        PricePerHour = pricePerHour;
        UpdatedAtUtc = utcNow;
    }

    private static void EnsureValid(DayOfWeek dayOfWeek, TimeOnly startsAt, TimeOnly endsAt)
    {
        if (!Enum.IsDefined(dayOfWeek))
        {
            throw new DomainException("Invalid day of week.");
        }

        if (startsAt >= endsAt)
        {
            throw new DomainException("Start time must be earlier than end time.");
        }

        if (!BookingSlots.IsBoundary(startsAt) || !BookingSlots.IsBoundary(endsAt))
        {
            throw new DomainException("Price periods start and end on the hour or half hour.");
        }
    }
}
