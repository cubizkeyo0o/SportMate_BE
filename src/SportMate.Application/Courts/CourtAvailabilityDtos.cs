using SportMate.Application.Sports;

namespace SportMate.Application.Courts;

public enum SlotStatus
{
    /// <summary>Inside operating hours, in the future and not booked: can be booked.</summary>
    Free,

    /// <summary>Taken by a confirmed booking or a running hold. Who booked it is never revealed.</summary>
    Booked,

    /// <summary>Outside the court's operating hours that day, or already started.</summary>
    Unavailable
}

/// <summary>
/// The 30-minute slots of each bookable court unit of <paramref name="Sport"/> in one venue, on the venue's
/// local calendar day <paramref name="Date"/>.
/// </summary>
/// <param name="Date">"yyyy-MM-dd", the requested day in the venue's local time.</param>
/// <param name="SlotMinutes">Length of one slot (30).</param>
public sealed record CourtAvailabilityResponse(
    string Date,
    DiscoveredCourtResponse Court,
    SportResponse Sport,
    int SlotMinutes,
    IReadOnlyList<CourtUnitSlotsResponse> Units);

/// <summary>
/// One court unit's slots for the day, from the venue's earliest opening to its latest closing time; empty when
/// the venue has no operating hours that day. <paramref name="CourtUnitId"/> is passed to
/// <c>POST /api/v1/bookings</c>.
/// </summary>
public sealed record CourtUnitSlotsResponse(
    Guid CourtUnitId,
    string Name,
    string Currency,
    IReadOnlyList<SlotResponse> Slots);

/// <param name="StartsAt">Court-local time, "HH:mm".</param>
/// <param name="EndsAt">Court-local time, "HH:mm".</param>
/// <param name="PricePerHour">The hourly price that applies to this slot; the slot itself costs half of it.</param>
public sealed record SlotResponse(
    string StartsAt,
    string EndsAt,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    SlotStatus Status,
    decimal PricePerHour);
