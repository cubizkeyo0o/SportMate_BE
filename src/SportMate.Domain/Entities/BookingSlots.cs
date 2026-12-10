namespace SportMate.Domain.Entities;

/// <summary>
/// Courts are booked in fixed 30-minute slots of the court's local time: bookings, operating hours and price
/// periods start and end on the hour or half hour (docs/BUSINESS_RULES.md section 11.4).
/// </summary>
public static class BookingSlots
{
    public const int SlotMinutes = 30;

    public static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(SlotMinutes);

    /// <summary>
    /// Whether the local time is a slot boundary (hh:00 or hh:30, no seconds).
    /// </summary>
    public static bool IsBoundary(TimeOnly time) =>
        time.Ticks % SlotLength.Ticks == 0;

    /// <summary>
    /// The slots from <paramref name="from"/> to <paramref name="to"/>, which must both be boundaries.
    /// </summary>
    public static IEnumerable<(TimeOnly Start, TimeOnly End)> Between(TimeOnly from, TimeOnly to)
    {
        var start = from;
        while (start < to)
        {
            var end = start.Add(SlotLength, out var wrappedDays);
            if (wrappedDays > 0)
            {
                // The slot ends at midnight: 24:00 is outside a local day, so the day has no further slot.
                yield break;
            }

            yield return (start, end);
            start = end;
        }
    }

    /// <summary>
    /// The total price of the local time range on one day: every 30-minute slot costs half the hourly price of
    /// the price period that contains it, or half of <paramref name="defaultPricePerHour"/> when no period does.
    /// Rounded once at the end to 2 decimals, halves away from zero.
    /// </summary>
    public static decimal TotalPrice(
        decimal defaultPricePerHour,
        IEnumerable<CourtSportPricePeriod> periodsOfDay,
        TimeOnly from,
        TimeOnly to)
    {
        var periods = periodsOfDay.ToList();
        var total = Between(from, to).Sum(slot => PricePerHourAt(defaultPricePerHour, periods, slot.Start, slot.End) / 2m);
        return decimal.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The hourly price that applies to one slot.
    /// </summary>
    public static decimal PricePerHourAt(
        decimal defaultPricePerHour,
        IEnumerable<CourtSportPricePeriod> periodsOfDay,
        TimeOnly slotStart,
        TimeOnly slotEnd) =>
        periodsOfDay.FirstOrDefault(p => p.Contains(slotStart, slotEnd))?.PricePerHour ?? defaultPricePerHour;
}
