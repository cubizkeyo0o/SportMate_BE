using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.API.Authentication;
using SportMate.Application.Auth;
using SportMate.Application.Media;

namespace SportMate.API.Controllers;

/// <summary>
/// Photos and videos of a venue and its court units, for the venue's managers. Per-venue ownership is checked
/// by <see cref="CourtMediaService"/>. Everyone sees the media through court discovery.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Admin + "," + Roles.CourtOwner)]
[Route("api/v1/courts/{courtId:guid}/media")]
[Produces("application/json")]
public sealed class CourtMediaController(CourtMediaService mediaService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MediaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MediaResponse>>> List(Guid courtId, CancellationToken cancellationToken) =>
        Ok(await mediaService.ListAsync(courtId, User.GetUserId(), User.GetUserRole(), cancellationToken));

    /// <summary>
    /// Uploads a photo (JPEG, PNG or WebP, at most 5 MB) of the venue, or of one of its court units when
    /// <c>court_unit_id</c> is given. Multipart form: <c>file</c>, optional <c>court_unit_id</c> and <c>caption</c>.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MediaInputRules.MaxImageBytes + 1024 * 1024)]
    [ProducesResponseType<MediaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UploadImage(
        Guid courtId,
        [FromForm] UploadImageForm form,
        CancellationToken cancellationToken)
    {
        // At most one byte more than allowed is read: enough for the service to report a file that is too large.
        byte[] content = [];
        if (form.File is not null)
        {
            content = new byte[Math.Min(form.File.Length, MediaInputRules.MaxImageBytes + 1)];
            await using var stream = form.File.OpenReadStream();
            await stream.ReadExactlyAsync(content, cancellationToken);
        }

        var media = await mediaService.AddImageAsync(
            courtId, User.GetUserId(), User.GetUserRole(), content, form.CourtUnitId, form.Caption, cancellationToken);
        return Created($"/api/v1/courts/{courtId}/media/{media.Id}", media);
    }

    /// <summary>Adds a YouTube video link of the venue or of one of its court units.</summary>
    [HttpPost("videos")]
    [ProducesResponseType<MediaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddVideo(Guid courtId, AddVideoRequest request, CancellationToken cancellationToken)
    {
        var media = await mediaService.AddVideoAsync(
            courtId, User.GetUserId(), User.GetUserRole(), request, cancellationToken);
        return Created($"/api/v1/courts/{courtId}/media/{media.Id}", media);
    }

    /// <summary>Moves the item first among its venue's (or court unit's) media; the venue's first photo is its cover.</summary>
    [HttpPost("{mediaId:guid}/move-first")]
    [ProducesResponseType<MediaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MediaResponse>> MoveFirst(Guid courtId, Guid mediaId, CancellationToken cancellationToken) =>
        await mediaService.MoveFirstAsync(courtId, mediaId, User.GetUserId(), User.GetUserRole(), cancellationToken);

    [HttpDelete("{mediaId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid courtId, Guid mediaId, CancellationToken cancellationToken)
    {
        await mediaService.DeleteAsync(courtId, mediaId, User.GetUserId(), User.GetUserRole(), cancellationToken);
        return NoContent();
    }

    public sealed class UploadImageForm
    {
        [FromForm(Name = "file")]
        public IFormFile? File { get; set; }

        [FromForm(Name = "court_unit_id")]
        public Guid? CourtUnitId { get; set; }

        [FromForm(Name = "caption")]
        public string? Caption { get; set; }
    }
}
