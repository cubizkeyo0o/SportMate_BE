using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.Application.Courts;

namespace SportMate.API.Controllers;

/// <summary>
/// Read-only court discovery for any authenticated user. Only Active courts are visible; inactive or unknown
/// courts are 404. Court management reads stay under <c>/api/v1/courts</c> with their own permissions.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/discovery/courts")]
[Produces("application/json")]
public sealed class CourtDiscoveryController(
    CourtDiscoveryService discoveryService,
    CourtAvailabilityService availabilityService) : ControllerBase
{
    /// <param name="sportId">Optional: only venues with a bookable court unit of this sport.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DiscoveredCourtResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<DiscoveredCourtResponse>>> List(
        [FromQuery(Name = "sport_id")] Guid? sportId,
        CancellationToken cancellationToken) =>
        Ok(await discoveryService.ListAsync(sportId, cancellationToken));

    [HttpGet("{courtId:guid}")]
    [ProducesResponseType<DiscoveredCourtResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DiscoveredCourtResponse>> Get(Guid courtId, CancellationToken cancellationToken) =>
        await discoveryService.GetAsync(courtId, cancellationToken);

    /// <summary>
    /// The venue's bookable court units (active, of an active sport) with their prices.
    /// </summary>
    [HttpGet("{courtId:guid}/units")]
    [ProducesResponseType<IReadOnlyList<DiscoveredCourtUnitResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DiscoveredCourtUnitResponse>>> ListUnits(
        Guid courtId,
        CancellationToken cancellationToken) =>
        Ok(await discoveryService.ListUnitsAsync(courtId, cancellationToken));

    /// <summary>
    /// The 30-minute slot grid of one venue for one sport on one day: each bookable court unit of the sport,
    /// with each slot's state (free, booked, unavailable) and hourly price.
    /// </summary>
    /// <param name="courtId">The venue.</param>
    /// <param name="sportId">Required: the sport to book.</param>
    /// <param name="date">Required: "yyyy-MM-dd", the day in the venue's local time.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("{courtId:guid}/availability")]
    [ProducesResponseType<CourtAvailabilityResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourtAvailabilityResponse>> Availability(
        Guid courtId,
        [FromQuery(Name = "sport_id")] Guid? sportId,
        [FromQuery(Name = "date")] string? date,
        CancellationToken cancellationToken) =>
        await availabilityService.GetAsync(courtId, sportId, date, cancellationToken);

    [HttpGet("{courtId:guid}/operating-hours")]
    [ProducesResponseType<IReadOnlyList<DiscoveredOperatingHourResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DiscoveredOperatingHourResponse>>> ListOperatingHours(
        Guid courtId,
        CancellationToken cancellationToken) =>
        Ok(await discoveryService.ListOperatingHoursAsync(courtId, cancellationToken));
}
