using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.API.Authentication;
using SportMate.Application.Auth;
using SportMate.Application.Courts;

namespace SportMate.API.Controllers;

/// <summary>
/// Time-of-week prices of a court unit. Per-venue ownership is checked by
/// <see cref="CourtUnitPricePeriodService"/>.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Admin + "," + Roles.CourtOwner)]
[Route("api/v1/courts/{courtId:guid}/units/{courtUnitId:guid}/price-periods")]
[Produces("application/json")]
public sealed class CourtUnitPricePeriodsController(CourtUnitPricePeriodService pricePeriodService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PricePeriodResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PricePeriodResponse>>> List(
        Guid courtId,
        Guid courtUnitId,
        CancellationToken cancellationToken) =>
        Ok(await pricePeriodService.ListAsync(courtId, courtUnitId, User.GetUserId(), User.GetUserRole(), cancellationToken));

    [HttpPost]
    [ProducesResponseType<PricePeriodResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add(
        Guid courtId,
        Guid courtUnitId,
        PricePeriodRequest request,
        CancellationToken cancellationToken)
    {
        var period = await pricePeriodService.AddAsync(
            courtId, courtUnitId, User.GetUserId(), User.GetUserRole(), request, cancellationToken);
        return Created($"/api/v1/courts/{courtId}/units/{courtUnitId}/price-periods/{period.Id}", period);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<PricePeriodResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PricePeriodResponse>> Update(
        Guid courtId,
        Guid courtUnitId,
        Guid id,
        PricePeriodRequest request,
        CancellationToken cancellationToken) =>
        await pricePeriodService.UpdateAsync(
            courtId, courtUnitId, id, User.GetUserId(), User.GetUserRole(), request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid courtId, Guid courtUnitId, Guid id, CancellationToken cancellationToken)
    {
        await pricePeriodService.DeleteAsync(
            courtId, courtUnitId, id, User.GetUserId(), User.GetUserRole(), cancellationToken);
        return NoContent();
    }
}
