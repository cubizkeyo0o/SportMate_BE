using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.Application.Locations;

namespace SportMate.API.Controllers;

/// <summary>
/// Finds places for the location of a play request. Signed-in users only: every call goes to an outside
/// geocoding service with a strict usage limit.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/locations")]
[Produces("application/json")]
public sealed class LocationsController(LocationService locationService) : ControllerBase
{
    /// <summary>Places matching an address, best match first (at most 5).</summary>
    [HttpGet("search")]
    [ProducesResponseType<IReadOnlyList<LocationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<LocationResponse>>> Search(
        [FromQuery] string? q,
        CancellationToken cancellationToken) =>
        Ok(await locationService.SearchAsync(q, cancellationToken));

    /// <summary>The place of a Google Maps link (full or maps.app.goo.gl): its name, address and coordinates.</summary>
    [HttpPost("resolve-link")]
    [ProducesResponseType<LocationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<LocationResponse>> ResolveLink(
        ResolveMapLinkRequest request,
        CancellationToken cancellationToken) =>
        await locationService.ResolveLinkAsync(request, cancellationToken);
}
