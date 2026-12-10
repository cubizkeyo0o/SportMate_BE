using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SportMate.Domain.Enums;
using SportMate.Infrastructure.Persistence.Seed;
using SportMate.IntegrationTests.Infrastructure;
using static SportMate.IntegrationTests.Infrastructure.BookingApi;

namespace SportMate.IntegrationTests.Courts;

/// <summary>
/// Time-of-week price periods (/api/v1/courts/{id}/sports/{sportId}/price-periods), the sport filter of court
/// discovery and the slot grid (/api/v1/discovery/courts/availability).
/// </summary>
public sealed class PricePeriodAndAvailabilityTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private const string AvailabilityPath = "/api/v1/discovery/courts/availability";
    private static readonly Guid Volleyball = SportSeed.Sports.Single(s => s.Slug == "volleyball").Id;
    private static readonly DateOnly Day = LocalDate();

    private static string PeriodsPath(Guid courtId, Guid sportId) => $"/api/v1/courts/{courtId}/sports/{sportId}/price-periods";

    private static object Period(int day, string startsAt, string endsAt, decimal price) =>
        new { day_of_week = day, starts_at = startsAt, ends_at = endsAt, price_per_hour = price };

    private static Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string token, object? body = null) =>
        client.SendAsync(AuthApi.Authorized(method, path, token, body));

    // ---- price periods ----

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.CourtOwner)]
    public async Task Managers_CanListAddUpdateAndDeletePricePeriods(UserRole role)
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var token = role == UserRole.Admin ? court.Admin.AccessToken : court.Owner.AccessToken;
        var path = PeriodsPath(court.Court.Id, Tennis);

        using var add = await Send(client, HttpMethod.Post, path, token, Period(1, "17:00", "22:00", 150_000m));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);
        var created = (await add.Content.ReadFromJsonAsync<PeriodDto>(AuthApi.Json))!;
        Assert.Equal((1, "17:00", "22:00", 150_000m), (created.DayOfWeek, created.StartsAt, created.EndsAt, created.PricePerHour));

        using var update = await Send(client, HttpMethod.Put, $"{path}/{created.Id}", token, Period(2, "18:00", "21:30", 170_000m));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = (await update.Content.ReadFromJsonAsync<PeriodDto>(AuthApi.Json))!;
        Assert.Equal((2, "18:00", "21:30", 170_000m), (updated.DayOfWeek, updated.StartsAt, updated.EndsAt, updated.PricePerHour));

        using var list = await Send(client, HttpMethod.Get, path, token);
        var periods = (await list.Content.ReadFromJsonAsync<List<PeriodDto>>(AuthApi.Json))!;
        Assert.Equal(created.Id, Assert.Single(periods).Id);

        using var delete = await Send(client, HttpMethod.Delete, $"{path}/{created.Id}", token);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using var empty = await Send(client, HttpMethod.Get, path, token);
        Assert.Empty((await empty.Content.ReadFromJsonAsync<List<PeriodDto>>(AuthApi.Json))!);
    }

    [Theory]
    [InlineData(UserRole.User)]
    [InlineData(UserRole.CourtOwner)] // not this court's owner
    public async Task NonManagers_Get403(UserRole role)
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var other = await CourtApi.LoginWithRoleAsync(factory, client, role);

        using var response = await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, Tennis), other.AccessToken,
            Period(1, "17:00", "22:00", 150_000m));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SportNotOnTheCourt_Returns404()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var response = await Send(client, HttpMethod.Get, PeriodsPath(court.Court.Id, Volleyball), court.Owner.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("17:15", "22:00", "starts_at")] // not a slot boundary
    [InlineData("17:00", "21:45", "ends_at")]
    [InlineData("22:00", "17:00", "ends_at")] // reversed
    [InlineData("17:00", "17:00", "ends_at")]
    public async Task Add_WithInvalidTimes_Returns400(string startsAt, string endsAt, string field)
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var response = await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, Tennis), court.Owner.AccessToken,
            Period(1, startsAt, endsAt, 150_000m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Add_RejectsOverlapOnSameDay_ButAllowsTouchingAndOtherDays()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var path = PeriodsPath(court.Court.Id, Tennis);
        var token = court.Owner.AccessToken;
        using (var first = await Send(client, HttpMethod.Post, path, token, Period(1, "17:00", "19:00", 150_000m)))
        {
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        }

        using var overlap = await Send(client, HttpMethod.Post, path, token, Period(1, "18:30", "20:00", 150_000m));
        using var touching = await Send(client, HttpMethod.Post, path, token, Period(1, "19:00", "20:00", 150_000m));
        using var otherDay = await Send(client, HttpMethod.Post, path, token, Period(2, "18:30", "20:00", 150_000m));
        using var otherSport = await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, Badminton), token,
            Period(1, "18:30", "20:00", 150_000m));

        Assert.Equal(HttpStatusCode.BadRequest, overlap.StatusCode);
        Assert.Equal(HttpStatusCode.Created, touching.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherDay.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherSport.StatusCode);
    }

    [Fact]
    public async Task DiscoverySports_ShowPricePeriods()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        using (await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, Tennis), court.Owner.AccessToken,
                   Period(6, "07:00", "11:00", 140_000m)))
        {
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);
        using var response = await Send(client, HttpMethod.Get, $"/api/v1/discovery/courts/{court.Court.Id}/sports", user.AccessToken);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var tennis = json.RootElement.EnumerateArray().Single(i => i.GetProperty("sport").GetProperty("slug").GetString() == "tennis");
        var period = Assert.Single(tennis.GetProperty("price_periods").EnumerateArray());
        Assert.Equal(6, period.GetProperty("day_of_week").GetInt32());
        Assert.Equal("07:00", period.GetProperty("starts_at").GetString());
        Assert.Equal("11:00", period.GetProperty("ends_at").GetString());
        Assert.Equal(140_000m, period.GetProperty("price_per_hour").GetDecimal());
    }

    // ---- sport filter ----

    [Fact]
    public async Task DiscoveryList_FiltersBySport()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client); // tennis and badminton
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var tennis = await Send(client, HttpMethod.Get, $"/api/v1/discovery/courts?sport_id={Tennis}", user.AccessToken);
        using var volleyball = await Send(client, HttpMethod.Get, $"/api/v1/discovery/courts?sport_id={Volleyball}", user.AccessToken);

        var tennisIds = (await tennis.Content.ReadFromJsonAsync<List<IdDto>>(AuthApi.Json))!.Select(c => c.Id).ToList();
        var volleyballIds = (await volleyball.Content.ReadFromJsonAsync<List<IdDto>>(AuthApi.Json))!.Select(c => c.Id).ToList();
        Assert.Contains(court.Court.Id, tennisIds);
        Assert.DoesNotContain(court.Court.Id, volleyballIds);
    }

    [Fact]
    public async Task DiscoveryList_SportFilter_SkipsCourtsWhoseSportWasRemoved()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        using (await Send(client, HttpMethod.Delete, $"/api/v1/courts/{court.Court.Id}/sports/{Tennis}", court.Admin.AccessToken))
        {
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);
        using var response = await Send(client, HttpMethod.Get, $"/api/v1/discovery/courts?sport_id={Tennis}", user.AccessToken);

        var ids = (await response.Content.ReadFromJsonAsync<List<IdDto>>(AuthApi.Json))!.Select(c => c.Id);
        Assert.DoesNotContain(court.Court.Id, ids);
    }

    // ---- availability ----

    [Fact]
    public async Task Availability_ShowsSlotStatesAndPrices()
    {
        using var client = factory.CreateClient();
        // Open 06:00-12:00 and 15:00-22:00 every day (14:00-15:00 closed).
        var court = await ArrangeCourtAsync(factory, client, periods: [("06:00", "12:00"), ("15:00", "22:00")]);
        using (await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, Tennis), court.Owner.AccessToken,
                   Period((int)Day.DayOfWeek, "17:00", "22:00", 150_000m)))
        {
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);
        await CreateBookingAsync(client, user.AccessToken,
            Body(court.BadmintonCourtSportId, VietnamTime(Day, "18:00"), VietnamTime(Day, "19:00")));

        var grid = await GetAvailabilityAsync(client, user.AccessToken, Tennis, Day);

        Assert.Equal(Day.ToString("yyyy-MM-dd"), grid.Date);
        Assert.Equal(30, grid.SlotMinutes);
        var courtSlots = grid.Courts.Single(c => c.Court.Id == court.Court.Id);
        Assert.Equal(court.TennisCourtSportId, courtSlots.CourtSportId);
        Assert.Equal("VND", courtSlots.Currency);

        var slots = courtSlots.Slots.ToDictionary(s => s.StartsAt);
        Assert.Equal("06:00", courtSlots.Slots[0].StartsAt);
        Assert.Equal("22:00", courtSlots.Slots[^1].EndsAt);
        Assert.Equal(32, courtSlots.Slots.Count); // 06:00-22:00
        Assert.Equal(("free", TennisPrice), (slots["06:00"].Status, slots["06:00"].PricePerHour));
        Assert.Equal("unavailable", slots["12:00"].Status); // between the opening periods
        Assert.Equal("unavailable", slots["14:30"].Status);
        // The badminton booking blocks the physical court for tennis too.
        Assert.Equal("booked", slots["18:00"].Status);
        Assert.Equal("booked", slots["18:30"].Status);
        Assert.Equal(("free", 150_000m), (slots["19:00"].Status, slots["19:00"].PricePerHour));
        Assert.Equal(("free", TennisPrice), (slots["16:30"].Status, slots["16:30"].PricePerHour));
        Assert.Equal(DateTime.SpecifyKind(Day.ToDateTime(new TimeOnly(11, 0)), DateTimeKind.Utc), slots["18:00"].StartsAtUtc);
    }

    [Fact]
    public async Task Availability_PastSlotsAreUnavailable_AndClosedDaysHaveNoSlots()
    {
        using var client = factory.CreateClient();
        var today = LocalDate(daysAhead: 0);
        var court = await ArrangeCourtAsync(factory, client, periods: [("00:00", "23:30")], days: [today.DayOfWeek]);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        var todayGrid = await GetAvailabilityAsync(client, user.AccessToken, Tennis, today);
        var tomorrowGrid = await GetAvailabilityAsync(client, user.AccessToken, Tennis, today.AddDays(1));

        var slots = todayGrid.Courts.Single(c => c.Court.Id == court.Court.Id).Slots;
        Assert.Equal("unavailable", slots[0].Status); // 00:00 today has passed
        Assert.All(slots.Where(s => s.StartsAtUtc <= DateTime.UtcNow), s => Assert.Equal("unavailable", s.Status));
        Assert.Empty(tomorrowGrid.Courts.Single(c => c.Court.Id == court.Court.Id).Slots);
    }

    [Fact]
    public async Task Availability_ListsOnlyActiveCourtsOfferingTheSport()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        var volleyball = await GetAvailabilityAsync(client, user.AccessToken, Volleyball, Day);
        Assert.DoesNotContain(volleyball.Courts, c => c.Court.Id == court.Court.Id);

        await factory.WithDbAsync(async db =>
        {
            (await db.Courts.FindAsync(court.Court.Id))!.SetStatus(CourtStatus.Inactive, DateTime.UtcNow);
            await db.SaveChangesAsync();
        });

        var tennis = await GetAvailabilityAsync(client, user.AccessToken, Tennis, Day);
        Assert.DoesNotContain(tennis.Courts, c => c.Court.Id == court.Court.Id);
    }

    [Theory]
    [InlineData("?date=2026-12-01", "sport_id")]
    [InlineData("?sport_id=SPORT", "date")]
    [InlineData("?sport_id=SPORT&date=01-12-2026", "date")]
    public async Task Availability_WithMissingOrInvalidQuery_Returns400(string query, string field)
    {
        using var client = factory.CreateClient();
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await Send(client, HttpMethod.Get, AvailabilityPath + query.Replace("SPORT", Tennis.ToString()), user.AccessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Availability_UnknownSport_Returns404_AndRequiresLogin()
    {
        using var client = factory.CreateClient();
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var unknown = await Send(client, HttpMethod.Get, $"{AvailabilityPath}?sport_id={Guid.NewGuid()}&date={Day:yyyy-MM-dd}", user.AccessToken);
        using var anonymous = await client.GetAsync($"{AvailabilityPath}?sport_id={Tennis}&date={Day:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static async Task<GridDto> GetAvailabilityAsync(HttpClient client, string token, Guid sportId, DateOnly date)
    {
        using var response = await Send(client, HttpMethod.Get, $"{AvailabilityPath}?sport_id={sportId}&date={date:yyyy-MM-dd}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GridDto>(AuthApi.Json))!;
    }

    private sealed record PeriodDto(Guid Id, int DayOfWeek, string StartsAt, string EndsAt, decimal PricePerHour);

    private sealed record IdDto(Guid Id);

    private sealed record GridDto(string Date, int SlotMinutes, List<CourtSlotsDto> Courts);

    private sealed record CourtSlotsDto(IdDto Court, Guid CourtSportId, string Currency, List<SlotDto> Slots);

    private sealed record SlotDto(string StartsAt, string EndsAt, DateTime StartsAtUtc, DateTime EndsAtUtc, string Status, decimal PricePerHour);
}
