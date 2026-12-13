using System.Net;
using System.Net.Http.Json;
using SportMate.IntegrationTests.Infrastructure;

namespace SportMate.IntegrationTests.Locations;

/// <summary>Location search for play requests. The geocoder and link expander are fakes (no network).</summary>
public sealed class LocationApiTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private const string BasePath = "/api/v1/locations";

    [Fact]
    public async Task Guests_CannotSearch()
    {
        using var client = factory.CreateClient();

        using var search = await client.GetAsync($"{BasePath}/search?q=Lu+Gia");
        using var resolve = await client.PostAsJsonAsync($"{BasePath}/resolve-link", new { url = FakeMapLinkExpander.ShortLink });

        Assert.Equal(HttpStatusCode.Unauthorized, search.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, resolve.StatusCode);
    }

    [Fact]
    public async Task Search_ReturnsPlacesWithAddressAndCoordinates()
    {
        using var client = factory.CreateClient();
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Get, $"{BasePath}/search?q={Uri.EscapeDataString("1 Lu Gia, District 11")}", user.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var place = Assert.Single((await response.Content.ReadFromJsonAsync<List<LocationDto>>(AuthApi.Json))!);
        Assert.Equal(FakeGeocoder.KnownAddress, place.Address);
        Assert.Equal(10.762346m, place.Latitude);
        Assert.Equal(106.661235m, place.Longitude);

        using var none = await client.SendAsync(AuthApi.Authorized(HttpMethod.Get, $"{BasePath}/search?q=nowhere", user.AccessToken));
        Assert.Empty((await none.Content.ReadFromJsonAsync<List<LocationDto>>(AuthApi.Json))!);
        using var tooShort = await client.SendAsync(AuthApi.Authorized(HttpMethod.Get, $"{BasePath}/search?q=ab", user.AccessToken));
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);
    }

    [Fact]
    public async Task ResolveLink_ReadsAShortLinkIntoNameAddressAndCoordinates()
    {
        using var client = factory.CreateClient();
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Post, $"{BasePath}/resolve-link", user.AccessToken, new { url = FakeMapLinkExpander.ShortLink }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var place = (await response.Content.ReadFromJsonAsync<LocationDto>(AuthApi.Json))!;
        Assert.Equal("Phu Tho Stadium", place.Name);
        Assert.Equal("Address at 10.7623456, 106.6612345", place.Address);
        Assert.Equal(10.762346m, place.Latitude);
        Assert.Equal(106.661235m, place.Longitude);
    }

    [Theory]
    [InlineData("https://evil.example/maps/place/x")]
    [InlineData("https://maps.app.goo.gl/Unknown")]
    public async Task ResolveLink_RejectsLinksThatAreNotGoogleMapsPlaces(string url)
    {
        using var client = factory.CreateClient();
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Post, $"{BasePath}/resolve-link", user.AccessToken, new { url }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed record LocationDto(string? Name, string Address, decimal Latitude, decimal Longitude);
}
