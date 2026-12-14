using SportMate.Application.Media;
using SportMate.Application.Sports;
using SportMate.Domain.Enums;

namespace SportMate.Application.Courts;

/// <summary>
/// Filters of the venue list; all optional. <paramref name="Query"/> matches the venue's name.
/// <paramref name="Date"/> ("yyyy-MM-dd"), <paramref name="StartsAt"/> and <paramref name="EndsAt"/> ("HH:mm", on
/// the hour or half hour) are the venue's local day and time and go together: only venues with a court unit
/// (of <paramref name="SportId"/>, when given) that can still be booked for that whole time are listed.
/// </summary>
public sealed record CourtSearch(
    Guid? SportId = null,
    string? Query = null,
    string? Date = null,
    string? StartsAt = null,
    string? EndsAt = null);

/// <summary>
/// A venue as shown to any authenticated user browsing courts. Unlike <see cref="CourtResponse"/> it carries
/// no management fields (owner, timestamps). Discovery only ever returns Active venues.
/// <paramref name="Sports"/> are the sports of its bookable court units (active court units of active sports),
/// by name. <paramref name="Media"/> are the photos and videos of the venue as a whole, in order; the first
/// photo is its cover.
/// </summary>
public sealed record DiscoveredCourtResponse(
    Guid Id,
    string Name,
    string? Description,
    string Address,
    string City,
    decimal Latitude,
    decimal Longitude,
    string TimeZoneId,
    CourtStatus Status,
    IReadOnlyList<SportResponse> Sports,
    IReadOnlyList<MediaResponse> Media);

/// <summary>
/// A bookable court unit of a venue: active, of an active sport. <paramref name="Id"/> is passed to
/// <c>POST /api/v1/bookings</c> in <c>court_unit_id</c>. <paramref name="PricePerHour"/> is the default hourly
/// price for every time no price period covers. <paramref name="Media"/> are its own photos and videos, in order.
/// </summary>
public sealed record DiscoveredCourtUnitResponse(
    Guid Id,
    string Name,
    SportResponse Sport,
    decimal PricePerHour,
    string Currency,
    IReadOnlyList<DiscoveredPricePeriodResponse> PricePeriods,
    IReadOnlyList<MediaResponse> Media);

/// <param name="DayOfWeek">0 = Sunday ... 6 = Saturday.</param>
/// <param name="OpensAt">Court-local time, "HH:mm".</param>
/// <param name="ClosesAt">Court-local time, "HH:mm".</param>
public sealed record DiscoveredOperatingHourResponse(int DayOfWeek, string OpensAt, string ClosesAt);
