using System.Globalization;
using System.Text.RegularExpressions;

namespace SportMate.Application.Locations;

/// <summary>
/// What a Google Maps link says about a place: its name, its coordinates and/or a search text, and where the map
/// was centred (a fallback only: it is not the place itself). Any of them may be missing.
/// </summary>
public sealed record MapLinkContent(
    string? PlaceName,
    decimal? Latitude,
    decimal? Longitude,
    string? Query,
    decimal? CentreLatitude = null,
    decimal? CentreLongitude = null)
{
    public bool HasCoordinates => Latitude is not null && Longitude is not null;

    public bool HasCentre => CentreLatitude is not null && CentreLongitude is not null;

    public bool HasLocation =>
        HasCoordinates || HasCentre || !string.IsNullOrWhiteSpace(Query) || !string.IsNullOrWhiteSpace(PlaceName);
}

/// <summary>
/// Recognises Google Maps links and reads the place out of them. Only https links to Google Maps hosts are
/// accepted, so the server never follows a link anywhere else.
/// </summary>
public static partial class GoogleMapsLinks
{
    public const int MaxUrlLength = 2048;

    /// <summary>Short links that redirect to a full Google Maps link.</summary>
    public static bool IsShortLink(Uri uri) =>
        IsHttps(uri)
        && (uri.Host.Equals("maps.app.goo.gl", StringComparison.OrdinalIgnoreCase)
            || (uri.Host.Equals("goo.gl", StringComparison.OrdinalIgnoreCase)
                && uri.AbsolutePath.StartsWith("/maps", StringComparison.OrdinalIgnoreCase)));

    /// <summary>Full links: google.&lt;tld&gt;/maps..., maps.google.&lt;tld&gt;/...</summary>
    public static bool IsFullLink(Uri uri)
    {
        if (!IsHttps(uri))
        {
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        if (MapsHost().IsMatch(host))
        {
            return true;
        }

        return GoogleHost().IsMatch(host)
            && (uri.AbsolutePath.Equals("/maps", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.StartsWith("/maps/", StringComparison.OrdinalIgnoreCase));
    }

    public static MapLinkContent Read(Uri uri)
    {
        var text = Uri.UnescapeDataString(uri.AbsoluteUri.Replace('+', ' '));
        string? placeName = null;
        decimal? latitude = null;
        decimal? longitude = null;
        string? query = null;

        // /maps/place/<name>/...: the place's name, or sometimes its address or "lat,lng".
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var placeIndex = Array.FindIndex(segments, s => s.Equals("place", StringComparison.OrdinalIgnoreCase));
        if (placeIndex >= 0 && placeIndex + 1 < segments.Length && !segments[placeIndex + 1].StartsWith('@'))
        {
            placeName = Clean(segments[placeIndex + 1]);
        }

        var searchIndex = Array.FindIndex(segments, s => s.Equals("search", StringComparison.OrdinalIgnoreCase));
        if (searchIndex >= 0 && searchIndex + 1 < segments.Length && !segments[searchIndex + 1].StartsWith('@'))
        {
            query = Clean(segments[searchIndex + 1]);
        }

        // !3d<lat>!4d<lng> is the place itself; @<lat>,<lng> is only where the map was centred.
        var pin = PlacePin().Match(text);
        if (pin.Success)
        {
            (latitude, longitude) = (Parse(pin.Groups[1].Value), Parse(pin.Groups[2].Value));
        }

        foreach (var name in new[] { "q", "query", "ll", "destination", "daddr", "center" })
        {
            var value = QueryValue(uri, name);
            if (value is null)
            {
                continue;
            }

            if (TryCoordinates(value, out var lat, out var lng))
            {
                if (latitude is null)
                {
                    (latitude, longitude) = (lat, lng);
                }
            }
            else
            {
                query ??= value;
            }
        }

        if (placeName is not null && TryCoordinates(placeName, out var placeLat, out var placeLng))
        {
            placeName = null;
            if (latitude is null)
            {
                (latitude, longitude) = (placeLat, placeLng);
            }
        }

        decimal? centreLatitude = null;
        decimal? centreLongitude = null;
        var centre = MapCentre().Match(text);
        if (centre.Success)
        {
            (centreLatitude, centreLongitude) = (Parse(centre.Groups[1].Value), Parse(centre.Groups[2].Value));
        }

        if (latitude is not null && !InRange(latitude.Value, longitude!.Value))
        {
            (latitude, longitude) = (null, null);
        }

        if (centreLatitude is not null && !InRange(centreLatitude.Value, centreLongitude!.Value))
        {
            (centreLatitude, centreLongitude) = (null, null);
        }

        return new MapLinkContent(placeName, latitude, longitude, query, centreLatitude, centreLongitude);
    }

    /// <summary>Rounds to the 6 decimals play requests keep.</summary>
    public static decimal Round(decimal coordinate) => decimal.Round(coordinate, 6, MidpointRounding.AwayFromZero);

    private static bool InRange(decimal latitude, decimal longitude) =>
        Math.Abs(latitude) <= 90 && Math.Abs(longitude) <= 180;

    private static bool IsHttps(Uri uri) =>
        uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo);

    private static string? QueryValue(Uri uri, string name)
    {
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            if (separator <= 0 || !pair[..separator].Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = Clean(pair[(separator + 1)..]);
            return string.IsNullOrEmpty(value) ? null : value;
        }

        return null;
    }

    private static string? Clean(string value)
    {
        var decoded = Uri.UnescapeDataString(value.Replace('+', ' ')).Trim();
        return decoded.Length == 0 ? null : decoded;
    }

    private static bool TryCoordinates(string value, out decimal latitude, out decimal longitude)
    {
        var match = CoordinatePair().Match(value);
        latitude = match.Success ? Parse(match.Groups[1].Value) : 0;
        longitude = match.Success ? Parse(match.Groups[2].Value) : 0;
        return match.Success;
    }

    private static decimal Parse(string value) => decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^maps\.google\.[a-z]{2,3}(\.[a-z]{2})?$")]
    private static partial Regex MapsHost();

    [GeneratedRegex(@"^(www\.)?google\.[a-z]{2,3}(\.[a-z]{2})?$")]
    private static partial Regex GoogleHost();

    [GeneratedRegex(@"!3d(-?\d{1,2}(?:\.\d+)?)!4d(-?\d{1,3}(?:\.\d+)?)")]
    private static partial Regex PlacePin();

    [GeneratedRegex(@"@(-?\d{1,2}\.\d+),(-?\d{1,3}\.\d+)")]
    private static partial Regex MapCentre();

    [GeneratedRegex(@"^\s*(-?\d{1,2}(?:\.\d+)?)\s*,\s*(-?\d{1,3}(?:\.\d+)?)\s*$")]
    private static partial Regex CoordinatePair();
}
