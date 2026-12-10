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
/// The 30-minute slots of every court that offers <paramref name="Sport"/>, on the local calendar day
/// <paramref name="Date"/> of each court.
/// </summary>
/// <param name="Date">"yyyy-MM-dd", the requested day in each court's local time.</param>
/// <param name="SlotMinutes">Length of one slot (30).</param>
public sealed record CourtAvailabilityResponse(
    string Date,
    SportResponse Sport,
    int SlotMinutes,
    IReadOnlyList<CourtSlotsResponse> Courts);

/// <summary>
/// One court's slots for the day, from its earliest opening to its latest closing time; empty when the court
/// has no operating hours that day. <paramref name="CourtSportId"/> is passed to <c>POST /api/v1/bookings</c>.
/// </summary>
public sealed record CourtSlotsResponse(
    DiscoveredCourtResponse Court,
    Guid CourtSportId,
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
