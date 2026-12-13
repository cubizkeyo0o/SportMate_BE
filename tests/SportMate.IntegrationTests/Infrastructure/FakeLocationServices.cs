using System.Globalization;
using SportMate.Application.Locations;

namespace SportMate.IntegrationTests.Infrastructure;

/// <summary>Stands in for Nominatim, so tests never reach the network.</summary>
public sealed class FakeGeocoder : IGeocoder
{
    public const string KnownAddress = "1 Lu Gia, District 11, Ho Chi Minh City";

    public Task<IReadOnlyList<GeocodedPlace>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<GeocodedPlace> places = query.Contains("Lu Gia", StringComparison.OrdinalIgnoreCase)
            ? [new GeocodedPlace("Phu Tho Stadium", KnownAddress, 10.7623456m, 106.6612345m)]
            : [];
        return Task.FromResult(places);
    }

    public Task<GeocodedPlace?> ReverseAsync(decimal latitude, decimal longitude, CancellationToken cancellationToken) =>
        Task.FromResult<GeocodedPlace?>(new GeocodedPlace(
            null, string.Create(CultureInfo.InvariantCulture, $"Address at {latitude}, {longitude}"), latitude, longitude));
}

/// <summary>Expands the one short link tests use, without the network.</summary>
public sealed class FakeMapLinkExpander : IMapLinkExpander
{
    public const string ShortLink = "https://maps.app.goo.gl/SportMateTest";

    public Task<Uri?> ExpandAsync(Uri shortLink, CancellationToken cancellationToken) =>
        Task.FromResult(shortLink.AbsoluteUri == ShortLink
            ? new Uri("https://www.google.com/maps/place/Phu+Tho+Stadium/@10.76,106.66,17z/data=!3d10.7623456!4d106.6612345")
            : null);
}
