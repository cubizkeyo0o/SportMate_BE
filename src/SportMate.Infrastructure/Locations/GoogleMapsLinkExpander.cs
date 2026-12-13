using System.Net;
using Microsoft.Extensions.Logging;
using SportMate.Application.Common;
using SportMate.Application.Locations;

namespace SportMate.Infrastructure.Locations;

/// <summary>
/// Follows a short Google Maps link through its redirects, reading only the Location headers. Every hop must be a
/// Google Maps link, so the server never requests anything else (the HttpClient does not redirect on its own).
/// </summary>
public sealed class GoogleMapsLinkExpander(HttpClient http, ILogger<GoogleMapsLinkExpander> logger) : IMapLinkExpander
{
    public const string HttpClientName = "google-maps-links";
    private const int MaxRedirects = 5;

    public async Task<Uri?> ExpandAsync(Uri shortLink, CancellationToken cancellationToken)
    {
        var current = shortLink;
        for (var hop = 0; hop < MaxRedirects; hop++)
        {
            if (GoogleMapsLinks.IsFullLink(current))
            {
                return current;
            }

            if (!GoogleMapsLinks.IsShortLink(current))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            HttpResponseMessage response;
            try
            {
                response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Expanding a Google Maps link failed.");
                throw new ServiceUnavailableException("Google Maps could not be reached. Try again in a moment.");
            }

            using (response)
            {
                if (response.StatusCode is < HttpStatusCode.MovedPermanently or > HttpStatusCode.PermanentRedirect
                    || response.Headers.Location is not { } location)
                {
                    return null;
                }

                current = location.IsAbsoluteUri ? location : new Uri(current, location);
            }
        }

        return GoogleMapsLinks.IsFullLink(current) ? current : null;
    }
}
