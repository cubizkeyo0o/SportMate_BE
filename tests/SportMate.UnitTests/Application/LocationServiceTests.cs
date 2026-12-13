using SportMate.Application.Common;
using SportMate.Application.Locations;

namespace SportMate.UnitTests.Application;

public sealed class LocationServiceTests
{
    private readonly FakeGeocoder geocoder = new();
    private readonly FakeExpander expander = new();
    private LocationService Service => new(geocoder, expander);

    [Fact]
    public async Task PlaceLink_UsesTheLinksNameAndPin_AndTheAddressAtThePin()
    {
        geocoder.Reverse = new GeocodedPlace("Somewhere", "12 Cong Hoa, Tan Binh, Ho Chi Minh City", 10.7623456m, 106.6612345m);

        var place = await Service.ResolveLinkAsync(new ResolveMapLinkRequest(
            "https://www.google.com/maps/place/Phu+Tho+Badminton/@10.76,106.65,17z/data=!3d10.7623456!4d106.6612345"),
            CancellationToken.None);

        Assert.Equal("Phu Tho Badminton", place.Name);
        Assert.Equal("12 Cong Hoa, Tan Binh, Ho Chi Minh City", place.Address);
        Assert.Equal(10.762346m, place.Latitude);
        Assert.Equal(106.661235m, place.Longitude);
        Assert.Equal((10.7623456m, 106.6612345m), geocoder.ReversedAt);
    }

    [Fact]
    public async Task ShortLink_IsExpandedFirst()
    {
        expander.Result = new Uri("https://maps.google.com/?q=10.5,106.5");
        geocoder.Reverse = new GeocodedPlace(null, "Address at the point", 10.5m, 106.5m);

        var place = await Service.ResolveLinkAsync(new ResolveMapLinkRequest("https://maps.app.goo.gl/AbC"), CancellationToken.None);

        Assert.Equal(new Uri("https://maps.app.goo.gl/AbC"), expander.Expanded);
        Assert.Equal("Address at the point", place.Address);
        Assert.Null(place.Name);
    }

    [Fact]
    public async Task NameAndAddressText_FallsBackToTheAddressPart_AndKeepsTheName()
    {
        geocoder.Results["12 Cong Hoa, Tan Binh"] = [new GeocodedPlace("Cong Hoa", "12 Cong Hoa, Tan Binh, HCMC", 10.8m, 106.65m)];

        var place = await Service.ResolveLinkAsync(new ResolveMapLinkRequest(
            "https://maps.google.com/?q=San+ABC,+12+Cong+Hoa,+Tan+Binh&ftid=0x1:0x2"), CancellationToken.None);

        Assert.Equal("San ABC", place.Name);
        Assert.Equal("12 Cong Hoa, Tan Binh", place.Address);
        Assert.Equal(10.8m, place.Latitude);
        Assert.Equal(["San ABC, 12 Cong Hoa, Tan Binh", "12 Cong Hoa, Tan Binh"], geocoder.Searches);
    }

    [Fact]
    public async Task PlaceLinkWithoutCoordinates_DropsLeadingPartsUntilTheStreetIsFound()
    {
        // What a shared maps.app.goo.gl link expands to: the place's name and address, no coordinates.
        expander.Result = new Uri("https://www.google.com/maps/place/Tennis+B%C3%ACnh+H%C6%B0ng+-+Q8,+C3%2F10XY,"
            + "+%C4%90.+Ph%E1%BA%A1m+H%C3%B9ng,+B%C3%ACnh+H%C6%B0ng,+H%E1%BB%93+Ch%C3%AD+Minh"
            + "/data=!4m2!3m1!1s0x31752e4c43fa5ac5:0x9c9d8ea7ea2579f9!18m1!1e1");
        geocoder.Results["Đ. Phạm Hùng, Bình Hưng, Hồ Chí Minh"] =
            [new GeocodedPlace(null, "Đường C4 Phạm Hủng, Xã Bình Hưng, Thành phố Hồ Chí Minh", 10.7293719m, 106.6729779m)];

        var place = await Service.ResolveLinkAsync(new ResolveMapLinkRequest("https://maps.app.goo.gl/Y6wZ"), CancellationToken.None);

        Assert.Equal("Tennis Bình Hưng - Q8", place.Name);
        Assert.Equal("C3/10XY, Đ. Phạm Hùng, Bình Hưng, Hồ Chí Minh", place.Address);
        Assert.Equal(10.729372m, place.Latitude);
        Assert.Equal(106.672978m, place.Longitude);
        Assert.Equal(3, geocoder.Searches.Count);
    }

    [Fact]
    public async Task LongTextNotFound_StopsAfterFourSearches()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Service.ResolveLinkAsync(
            new ResolveMapLinkRequest("https://www.google.com/maps/place/A,+B,+C,+D,+E,+F,+G"), CancellationToken.None));

        Assert.Equal(["A, B, C, D, E, F, G", "B, C, D, E, F, G", "C, D, E, F, G", "D, E, F, G"], geocoder.Searches);
    }

    [Fact]
    public async Task PlaceThatCannotBeFound_IsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => Service.ResolveLinkAsync(
            new ResolveMapLinkRequest("https://www.google.com/maps/search/nowhere+at+all"), CancellationToken.None));

    [Theory]
    [InlineData(null)]
    [InlineData("not a link")]
    [InlineData("https://evil.example/maps/place/x")]
    [InlineData("https://www.google.com/maps")]
    public async Task UnusableLinks_AreRejectedOnTheUrlField(string? url)
    {
        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            Service.ResolveLinkAsync(new ResolveMapLinkRequest(url), CancellationToken.None));

        Assert.Contains("url", exception.Errors.Keys);
    }

    [Fact]
    public async Task ShortLinkLeadingNowhere_IsRejected()
    {
        expander.Result = null;

        await Assert.ThrowsAsync<ValidationException>(() =>
            Service.ResolveLinkAsync(new ResolveMapLinkRequest("https://maps.app.goo.gl/Gone"), CancellationToken.None));
    }

    [Fact]
    public async Task Search_ReturnsRoundedPlaces_AndNeedsThreeCharacters()
    {
        geocoder.Results["Phu Tho"] = [new GeocodedPlace("Phu Tho", "Phu Tho Stadium, District 11", 10.76234567m, 106.66123456m)];

        var places = await Service.SearchAsync("  Phu Tho ", CancellationToken.None);

        var place = Assert.Single(places);
        Assert.Equal(10.762346m, place.Latitude);
        Assert.Equal(106.661235m, place.Longitude);
        await Assert.ThrowsAsync<ValidationException>(() => Service.SearchAsync("ab", CancellationToken.None));
    }

    private sealed class FakeGeocoder : IGeocoder
    {
        public Dictionary<string, IReadOnlyList<GeocodedPlace>> Results { get; } = [];
        public List<string> Searches { get; } = [];
        public GeocodedPlace? Reverse { get; set; }
        public (decimal, decimal)? ReversedAt { get; private set; }

        public Task<IReadOnlyList<GeocodedPlace>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
        {
            Searches.Add(query);
            return Task.FromResult(Results.GetValueOrDefault(query) ?? []);
        }

        public Task<GeocodedPlace?> ReverseAsync(decimal latitude, decimal longitude, CancellationToken cancellationToken)
        {
            ReversedAt = (latitude, longitude);
            return Task.FromResult(Reverse);
        }
    }

    private sealed class FakeExpander : IMapLinkExpander
    {
        public Uri? Result { get; set; }
        public Uri? Expanded { get; private set; }

        public Task<Uri?> ExpandAsync(Uri shortLink, CancellationToken cancellationToken)
        {
            Expanded = shortLink;
            return Task.FromResult(Result);
        }
    }
}
