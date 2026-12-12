using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMate.Application.Media;

namespace SportMate.API.Controllers;

/// <summary>
/// Serves uploaded photos. Open to everyone, like court discovery: photos of venues are public. Keys are random,
/// and anything that is not a stored key is 404.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/media")]
public sealed class MediaFilesController(IMediaStorage storage) : ControllerBase
{
    [HttpGet("{key}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Get(string key)
    {
        var file = storage.OpenRead(key);
        if (file is null)
        {
            return NotFound();
        }

        // A key always names the same bytes: a new upload gets a new key.
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(file, MediaInputRules.ContentType(key));
    }
}
