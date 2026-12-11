using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.Application.Sports;

namespace SportMate.API.Controllers;

/// <summary>
/// Read-only sport catalog, open to guests. Sports are seeded; there are no create/update/delete endpoints.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/sports")]
[Produces("application/json")]
public sealed class SportsController(SportService sportService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SportResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SportResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await sportService.ListActiveAsync(cancellationToken));
}
