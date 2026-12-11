using System.Net;
using System.Text.Json;
using SportMate.IntegrationTests.Infrastructure;

namespace SportMate.IntegrationTests;

public sealed class SwaggerTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    [Fact]
    public async Task SwaggerDocument_ExposesBearerSchemeOnProtectedEndpointsOnly()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());

        var paths = root.GetProperty("paths");
        Assert.True(RequiresBearer(paths, "/api/v1/users/me", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/users/me", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/auth/logout", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{id}", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{id}", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/units", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/units", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/units/{courtUnitId}", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/units/{courtUnitId}", "delete"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/operating-hours", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/operating-hours", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/operating-hours/{id}", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/operating-hours/{id}", "delete"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/batch", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/me", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/{id}", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/{id}/pay", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/{id}/cancel", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/{id}/complete", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/bookings/{id}/no-show", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/bookings", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/units/{courtUnitId}/price-periods", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/courts/{courtId}/units/{courtUnitId}/price-periods/{id}", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/users/me/sports", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/users/me/sports/{sportId}", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/users/me/sports/{sportId}", "delete"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}", "put"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/me", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/me/participations", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/participants", "get"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/participants", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/participants/{participantId}/accept", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/participants/{participantId}/reject", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/withdraw", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/cancel", "post"));
        Assert.True(RequiresBearer(paths, "/api/v1/play-requests/{id}/complete", "post"));
        Assert.False(RequiresBearer(paths, "/api/v1/auth/login", "post"));
        Assert.False(RequiresBearer(paths, "/api/v1/auth/register", "post"));
        Assert.False(RequiresBearer(paths, "/api/v1/auth/refresh", "post"));
        Assert.False(RequiresBearer(paths, "/api/v1/play-requests/{id}", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/play-requests", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/sports", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/discovery/courts/{courtId}/operating-hours", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/discovery/courts/{courtId}/availability", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/discovery/courts/{courtId}/units", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/discovery/courts/{courtId}", "get"));
        Assert.False(RequiresBearer(paths, "/api/v1/discovery/courts", "get"));
    }

    private static bool RequiresBearer(JsonElement paths, string path, string method) =>
        paths.GetProperty(path).GetProperty(method).TryGetProperty("security", out var security)
        && security.EnumerateArray().Any(requirement => requirement.TryGetProperty("Bearer", out _));
}
