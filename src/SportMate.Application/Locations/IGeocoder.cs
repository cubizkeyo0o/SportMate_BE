namespace SportMate.Application.Locations;

/// <summary>A place known to the geocoding service.</summary>
public sealed record GeocodedPlace(string? Name, string Address, decimal Latitude, decimal Longitude);

/// <summary>
/// Turns addresses into coordinates and back, through an outside service. Throws
/// <see cref="Common.ServiceUnavailableException"/> when that service cannot be reached.
/// </summary>
public interface IGeocoder
{
    Task<IReadOnlyList<GeocodedPlace>> SearchAsync(string query, int limit, CancellationToken cancellationToken);

    Task<GeocodedPlace?> ReverseAsync(decimal latitude, decimal longitude, CancellationToken cancellationToken);
}

/// <summary>
/// Follows the redirects of a short Google Maps link (maps.app.goo.gl) to the full link, without downloading any
/// page. Returns null when the link does not lead to a Google Maps link.
/// </summary>
public interface IMapLinkExpander
{
    Task<Uri?> ExpandAsync(Uri shortLink, CancellationToken cancellationToken);
}
