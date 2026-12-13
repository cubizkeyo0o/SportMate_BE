using SportMate.Application.Common;
using SportMate.Domain.Entities;

namespace SportMate.Application.Locations;

/// <summary>
/// Finds the place a player means, for the location of a play request: from a Google Maps link, or from an
/// address they type. The results are suggestions; the player reviews them before saving.
/// </summary>
public sealed class LocationService(IGeocoder geocoder, IMapLinkExpander linkExpander)
{
    public const int MinQueryLength = 3;
    public const int MaxResults = 5;

    /// <summary>Searches one link may cost: the map service allows one a second.</summary>
    public const int MaxLinkLookups = 4;

    public async Task<IReadOnlyList<LocationResponse>> SearchAsync(string? query, CancellationToken cancellationToken)
    {
        var text = query?.Trim() ?? string.Empty;
        if (text.Length < MinQueryLength || text.Length > PlayRequest.AddressMaxLength)
        {
            throw Invalid("q", $"Enter an address of {MinQueryLength} to {PlayRequest.AddressMaxLength} characters.");
        }

        var places = await geocoder.SearchAsync(text, MaxResults, cancellationToken);
        return places.Select(place => ToResponse(place.Name, place)).ToList();
    }

    public async Task<LocationResponse> ResolveLinkAsync(ResolveMapLinkRequest request, CancellationToken cancellationToken)
    {
        var url = request.Url?.Trim();
        if (string.IsNullOrEmpty(url)
            || url.Length > GoogleMapsLinks.MaxUrlLength
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || !(GoogleMapsLinks.IsShortLink(uri) || GoogleMapsLinks.IsFullLink(uri)))
        {
            throw Invalid("url", "Paste a Google Maps link (google.com/maps/... or maps.app.goo.gl/...).");
        }

        if (GoogleMapsLinks.IsShortLink(uri))
        {
            uri = await linkExpander.ExpandAsync(uri, cancellationToken)
                ?? throw Invalid("url", "This link does not lead to a place on Google Maps.");
        }

        var link = GoogleMapsLinks.Read(uri);
        if (!link.HasLocation)
        {
            throw Invalid("url", "This link has no place in it. Open the place in Google Maps, tap Share and copy the link.");
        }

        // A place link reads "Name, address": the name is the part before the first comma.
        var name = FirstPart(link.PlaceName ?? link.Query);
        if (link.HasCoordinates)
        {
            var place = await geocoder.ReverseAsync(link.Latitude!.Value, link.Longitude!.Value, cancellationToken);
            var address = place?.Address ?? link.Query ?? link.PlaceName;
            if (address is null)
            {
                throw NotFound();
            }

            return new LocationResponse(
                Fit(name ?? place?.Name, PlayRequest.LocationNameMaxLength),
                Fit(address, PlayRequest.AddressMaxLength)!,
                GoogleMapsLinks.Round(link.Latitude.Value),
                GoogleMapsLinks.Round(link.Longitude.Value));
        }

        // A name or search text only, such as "Name, C3/10XY, Street, Ward, City". The map service rarely knows
        // the place's name or an unusual house number, so look the text up, then again without its first part,
        // and so on, down to the last two parts.
        var text = link.PlaceName ?? link.Query;
        if (text is not null)
        {
            var parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var lastStart = Math.Min(Math.Max(parts.Length - 2, 0), MaxLinkLookups - 1);
            for (var start = 0; start <= lastStart; start++)
            {
                var found = await FirstAsync(string.Join(", ", parts[start..]), cancellationToken);
                if (found is null)
                {
                    continue;
                }

                // Found only near the address (the street, the ward): keep the address the link gives, which is
                // what the player recognises, with the coordinates found for it.
                var address = start == 0 ? found.Address : string.Join(", ", parts[1..]);
                return ToResponse(name ?? found.Name, address, found);
            }
        }

        if (link.HasCentre)
        {
            var place = await geocoder.ReverseAsync(link.CentreLatitude!.Value, link.CentreLongitude!.Value, cancellationToken);
            if (place is not null)
            {
                return ToResponse(name ?? place.Name, place);
            }
        }

        throw NotFound();
    }

    private async Task<GeocodedPlace?> FirstAsync(string text, CancellationToken cancellationToken) =>
        (await geocoder.SearchAsync(text, 1, cancellationToken)).FirstOrDefault();

    private static LocationResponse ToResponse(string? name, GeocodedPlace place) => ToResponse(name, place.Address, place);

    private static LocationResponse ToResponse(string? name, string address, GeocodedPlace place) => new(
        Fit(name, PlayRequest.LocationNameMaxLength),
        Fit(address, PlayRequest.AddressMaxLength)!,
        GoogleMapsLinks.Round(place.Latitude),
        GoogleMapsLinks.Round(place.Longitude));

    private static string? FirstPart(string? text)
    {
        var comma = text?.IndexOf(',') ?? -1;
        return comma > 0 ? text![..comma].Trim() : text;
    }

    /// <summary>Trims to the column length, cutting at the last comma that fits.</summary>
    private static string? Fit(string? value, int maxLength)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text.Length <= maxLength)
        {
            return text;
        }

        var cut = text.LastIndexOf(',', maxLength - 1);
        return (cut > 0 ? text[..cut] : text[..maxLength]).Trim();
    }

    private static ValidationException Invalid(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });

    private static NotFoundException NotFound() =>
        new("Could not find this place. Try entering its address instead.");
}
