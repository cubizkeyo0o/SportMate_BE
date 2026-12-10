using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.API.Authentication;
using SportMate.Application.Auth;
using SportMate.Application.Courts;

namespace SportMate.API.Controllers;

/// <summary>
/// The court units of a venue (for example "Court 1", one sport each). Per-venue ownership is checked by
/// <see cref="CourtUnitService"/>.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Admin + "," + Roles.CourtOwner)]
[Route("api/v1/courts/{courtId:guid}/units")]
[Produces("application/json")]
public sealed class CourtUnitsController(CourtUnitService courtUnitService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CourtUnitResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CourtUnitResponse>>> List(
        Guid courtId,
        CancellationToken cancellationToken) =>
        Ok(await courtUnitService.ListAsync(courtId, User.GetUserId(), User.GetUserRole(), cancellationToken));

    [HttpPost]
    [ProducesResponseType<CourtUnitResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add(
        Guid courtId,
        AddCourtUnitRequest request,
        CancellationToken cancellationToken)
    {
        var courtUnit = await courtUnitService.AddAsync(
            courtId, User.GetUserId(), User.GetUserRole(), request, cancellationToken);
        return Created($"/api/v1/courts/{courtId}/units/{courtUnit.Id}", courtUnit);
    }

    [HttpPut("{courtUnitId:guid}")]
    [ProducesResponseType<CourtUnitResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourtUnitResponse>> Update(
        Guid courtId,
        Guid courtUnitId,
        UpdateCourtUnitRequest request,
        CancellationToken cancellationToken) =>
        await courtUnitService.UpdateAsync(
            courtId, courtUnitId, User.GetUserId(), User.GetUserRole(), request, cancellationToken);

    /// <summary>
    /// Deactivates the court unit (the record is kept). Idempotent: always 204 for a manageable venue.
    /// </summary>
    [HttpDelete("{courtUnitId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid courtId, Guid courtUnitId, CancellationToken cancellationToken)
    {
        await courtUnitService.DeactivateAsync(courtId, courtUnitId, User.GetUserId(), User.GetUserRole(), cancellationToken);
        return NoContent();
    }
}
