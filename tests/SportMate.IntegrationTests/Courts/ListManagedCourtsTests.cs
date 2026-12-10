using System.Net;
using System.Net.Http.Json;
using SportMate.Domain.Enums;
using SportMate.IntegrationTests.Infrastructure;

namespace SportMate.IntegrationTests.Courts;

/// <summary>
/// GET /api/v1/courts (the caller's manageable courts) and GET /api/v1/court-owners (owners an Admin can assign).
/// </summary>
public sealed class ListManagedCourtsTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private const string CourtOwnersPath = "/api/v1/court-owners";

    // --- GET /api/v1/courts ---

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(CourtApi.BasePath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_ByUser_Returns403()
    {
        using var client = factory.CreateClient();
        var user = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.User);

        using var response = await ListAsync(client, user.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task List_ByCourtOwner_ReturnsOnlyAssignedCourts_IncludingInactive_OrderedByName()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var otherOwner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var courtB = await CreateNamedCourtAsync(client, admin.AccessToken, owner.User.Id, "B court");
        var courtA = await CreateNamedCourtAsync(client, admin.AccessToken, owner.User.Id, "A court");
        await CreateNamedCourtAsync(client, admin.AccessToken, otherOwner.User.Id, "Other owner's court");
        var inactiveB = await SetStatusAsync(client, admin.AccessToken, courtB, "inactive");

        using var response = await ListAsync(client, owner.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courts = await ReadCourtsAsync(response);
        Assert.Equal([courtA, inactiveB], courts);
    }

    [Fact]
    public async Task List_ByCourtOwnerWithoutCourts_ReturnsEmptyList()
    {
        using var client = factory.CreateClient();
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);

        using var response = await ListAsync(client, owner.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadCourtsAsync(response));
    }

    [Fact]
    public async Task List_ByAdmin_ReturnsCourtsOfEveryOwner_IncludingInactive()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var otherAdmin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var otherOwner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var first = await CourtApi.CreateCourtAsync(client, admin.AccessToken, owner.User.Id);
        var second = await CourtApi.CreateCourtAsync(client, admin.AccessToken, otherOwner.User.Id);
        var inactive = await SetStatusAsync(client, admin.AccessToken, second, "inactive");

        using var response = await ListAsync(client, otherAdmin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courts = await ReadCourtsAsync(response);
        Assert.Contains(first, courts);
        Assert.Contains(inactive, courts);
    }

    [Fact]
    public async Task List_ByOwnerWhoLostTheCourtOwnerRole_Returns403()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        await CourtApi.CreateCourtAsync(client, admin.AccessToken, owner.User.Id);
        await factory.ChangeRoleAsync(owner.User.Id, UserRole.User);

        using var response = await ListAsync(client, owner.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // --- GET /api/v1/court-owners ---

    [Fact]
    public async Task CourtOwners_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(CourtOwnersPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(UserRole.User)]
    [InlineData(UserRole.CourtOwner)]
    public async Task CourtOwners_ByNonAdmin_Returns403(UserRole role)
    {
        using var client = factory.CreateClient();
        var caller = await CourtApi.LoginWithRoleAsync(factory, client, role);

        using var response = await client.SendAsync(
            AuthApi.Authorized(HttpMethod.Get, CourtOwnersPath, caller.AccessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CourtOwners_ByAdmin_ListsOnlyActiveCourtOwners()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var suspendedOwner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var user = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.User);
        await factory.SuspendAsync(suspendedOwner.User.Id);

        using var response = await client.SendAsync(
            AuthApi.Authorized(HttpMethod.Get, CourtOwnersPath, admin.AccessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var owners = (await response.Content.ReadFromJsonAsync<List<CourtOwnerDto>>(AuthApi.Json))!;
        Assert.Contains(new CourtOwnerDto(owner.User.Id, owner.User.DisplayName, owner.User.Email), owners);
        Assert.DoesNotContain(owners, o => o.Id == suspendedOwner.User.Id);
        Assert.DoesNotContain(owners, o => o.Id == user.User.Id);
        Assert.DoesNotContain(owners, o => o.Id == admin.User.Id);
    }

    private static Task<HttpResponseMessage> ListAsync(HttpClient client, string accessToken) =>
        client.SendAsync(AuthApi.Authorized(HttpMethod.Get, CourtApi.BasePath, accessToken));

    private static async Task<List<CourtApi.CourtDto>> ReadCourtsAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<List<CourtApi.CourtDto>>(AuthApi.Json))!;

    private static async Task<CourtApi.CourtDto> CreateNamedCourtAsync(
        HttpClient client,
        string adminToken,
        Guid ownerId,
        string name)
    {
        var body = CourtApi.ValidCreateBody(ownerId);
        body["name"] = name;
        using var response = await CourtApi.CreateAsync(client, adminToken, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await CourtApi.ReadCourtAsync(response);
    }

    private static async Task<CourtApi.CourtDto> SetStatusAsync(
        HttpClient client,
        string adminToken,
        CourtApi.CourtDto court,
        string status)
    {
        using var response = await CourtApi.UpdateAsync(client, adminToken, court.Id, CourtApi.UpdateBodyFrom(court, status));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CourtApi.ReadCourtAsync(response);
    }

    private sealed record CourtOwnerDto(Guid Id, string DisplayName, string Email);
}
