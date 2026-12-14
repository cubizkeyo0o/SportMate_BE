using System.Net;
using System.Net.Http.Json;
using SportMate.Domain.Enums;
using SportMate.IntegrationTests.Infrastructure;
using static SportMate.IntegrationTests.Infrastructure.BookingApi;

namespace SportMate.IntegrationTests.Courts;

/// <summary>
/// The venue list filters of court discovery (GET /api/v1/discovery/courts): the name search and the day and
/// time a court unit must still be free.
/// </summary>
public sealed class CourtSearchTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private const string ListPath = "/api/v1/discovery/courts";
    private static readonly DateOnly Day = LocalDate();

    [Fact]
    public async Task NameSearch_FindsVenuesWhoseNameContainsTheText_IgnoringCase()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var word = "Zeta" + Guid.NewGuid().ToString("N")[..8];
        var matching = await CreateNamedCourtAsync(client, admin.AccessToken, owner.User.Id, $"Sân {word} Arena");
        var other = await CreateNamedCourtAsync(client, admin.AccessToken, owner.User.Id, "Another venue");

        var ids = await ListIdsAsync(client, $"?q={word.ToLowerInvariant()}");

        Assert.Contains(matching, ids);
        Assert.DoesNotContain(other, ids);
    }

    [Fact]
    public async Task NameSearch_TreatsWildcardsAsText()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        await CreateNamedCourtAsync(client, admin.AccessToken, owner.User.Id, "Plain venue");

        Assert.Empty(await ListIdsAsync(client, "?q=%25"));
        Assert.Empty(await ListIdsAsync(client, "?q=_"));
    }

    [Fact]
    public async Task TimeFilter_ListsOnlyVenuesWithACourtUnitFreeForTheWholeTime()
    {
        using var client = factory.CreateClient();
        // Open 06:00-12:00, 12:00-14:00 and 15:00-22:00 every day; two tennis court units and one badminton.
        var court = await ArrangeCourtAsync(factory, client);
        var player = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.User);
        await CreateBookingAsync(client, player.AccessToken,
            Body(court.TennisCourtUnitId, VietnamTime(Day, "17:00"), VietnamTime(Day, "18:00")));
        await CreateBookingAsync(client, player.AccessToken,
            Body(court.SecondTennisCourtUnitId, VietnamTime(Day, "17:30"), VietnamTime(Day, "18:30")));

        async Task<bool> Listed(Guid sport, string startsAt, string endsAt) =>
            (await ListIdsAsync(client, $"?sport_id={sport}&date={Day:yyyy-MM-dd}&starts_at={startsAt}&ends_at={endsAt}"))
            .Contains(court.Court.Id);

        Assert.False(await Listed(Tennis, "17:00", "18:00"));     // both tennis court units taken for part of it
        Assert.True(await Listed(Tennis, "18:00", "19:00"));      // tennis 1 is free again
        Assert.True(await Listed(Badminton, "17:00", "18:00"));   // other sport, other court unit
        Assert.True(await Listed(Tennis, "11:00", "13:00"));      // touching periods cover it
        Assert.False(await Listed(Tennis, "13:30", "15:00"));     // 14:00-15:00 is closed
        Assert.False(await Listed(Tennis, "21:30", "22:30"));     // past closing
    }

    [Fact]
    public async Task TimeFilter_WithoutSport_CountsEveryCourtUnit_AndSkipsTimesThatHavePassed()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var player = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.User);
        foreach (var unit in new[] { court.TennisCourtUnitId, court.SecondTennisCourtUnitId })
        {
            await CreateBookingAsync(client, player.AccessToken,
                Body(unit, VietnamTime(Day, "09:00"), VietnamTime(Day, "10:00")));
        }

        var free = await ListIdsAsync(client, $"?date={Day:yyyy-MM-dd}&starts_at=09:00&ends_at=10:00");
        var past = await ListIdsAsync(client, $"?date={LocalDate(daysAhead: -1):yyyy-MM-dd}&starts_at=09:00&ends_at=10:00");

        Assert.Contains(court.Court.Id, free); // the badminton court unit is still free
        Assert.DoesNotContain(court.Court.Id, past);
    }

    [Theory]
    [InlineData("?date=2099-12-01", "starts_at")]
    [InlineData("?starts_at=17:00&ends_at=18:00", "date")]
    [InlineData("?date=01-12-2099&starts_at=17:00&ends_at=18:00", "date")]
    [InlineData("?date=2099-12-01&starts_at=17:15&ends_at=18:00", "starts_at")]
    [InlineData("?date=2099-12-01&starts_at=18:00&ends_at=17:00", "ends_at")]
    public async Task InvalidFilters_Return400(string query, string field)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ListPath + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task TooLongSearchText_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{ListPath}?q={new string('a', 101)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<Guid> CreateNamedCourtAsync(HttpClient client, string adminToken, Guid ownerId, string name)
    {
        var body = CourtApi.ValidCreateBody(ownerId);
        body["name"] = name;
        using var response = await CourtApi.CreateAsync(client, adminToken, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await CourtApi.ReadCourtAsync(response)).Id;
    }

    private static async Task<List<Guid>> ListIdsAsync(HttpClient client, string query)
    {
        using var response = await client.GetAsync(ListPath + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<IdDto>>(AuthApi.Json))!.Select(c => c.Id).ToList();
    }

    private sealed record IdDto(Guid Id);
}
