using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SportMate.Domain.Enums;
using SportMate.Infrastructure.Persistence.Seed;
using SportMate.IntegrationTests.Infrastructure;
using static SportMate.IntegrationTests.Infrastructure.BookingApi;

namespace SportMate.IntegrationTests.Courts;

/// <summary>
/// Time-of-week price periods (/api/v1/courts/{id}/units/{unitId}/price-periods), the sport filter of court
/// discovery and the slot grid of a venue (/api/v1/discovery/courts/{id}/availability).
/// </summary>
public sealed class PricePeriodAndAvailabilityTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private static string AvailabilityPath(Guid courtId) => $"/api/v1/discovery/courts/{courtId}/availability";
    private static readonly Guid Volleyball = SportSeed.Sports.Single(s => s.Slug == "volleyball").Id;
    private static readonly DateOnly Day = LocalDate();

    private static string PeriodsPath(Guid courtId, Guid courtUnitId) => $"/api/v1/courts/{courtId}/units/{courtUnitId}/price-periods";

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
        var path = PeriodsPath(court.Court.Id, court.TennisCourtUnitId);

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

        using var response = await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, court.TennisCourtUnitId), other.AccessToken,
            Period(1, "17:00", "22:00", 150_000m));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CourtUnitNotOfTheVenue_Returns404()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var otherCourt = await ArrangeCourtAsync(factory, client);

        using var unknown = await Send(client, HttpMethod.Get, PeriodsPath(court.Court.Id, Guid.NewGuid()), court.Owner.AccessToken);
        using var foreign = await Send(client, HttpMethod.Get, PeriodsPath(court.Court.Id, otherCourt.TennisCourtUnitId), court.Admin.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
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

        using var response = await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, court.TennisCourtUnitId), court.Owner.AccessToken,
            Period(1, startsAt, endsAt, 150_000m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Add_RejectsOverlapOnSameDay_ButAllowsTouchingAndOtherDays()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var path = PeriodsPath(court.Court.Id, court.TennisCourtUnitId);
        var token = court.Owner.AccessToken;
        using (var first = await Send(client, HttpMethod.Post, path, token, Period(1, "17:00", "19:00", 150_000m)))
        {
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        }

        using var overlap = await Send(client, HttpMethod.Post, path, token, Period(1, "18:30", "20:00", 150_000m));
        using var touching = await Send(client, HttpMethod.Post, path, token, Period(1, "19:00", "20:00", 150_000m));
        using var otherDay = await Send(client, HttpMethod.Post, path, token, Period(2, "18:30", "20:00", 150_000m));
        using var otherUnit = await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, court.SecondTennisCourtUnitId), token,
            Period(1, "18:30", "20:00", 150_000m));

        Assert.Equal(HttpStatusCode.BadRequest, overlap.StatusCode);
        Assert.Equal(HttpStatusCode.Created, touching.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherDay.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherUnit.StatusCode);
    }

    [Fact]
    public async Task DiscoveryUnits_ShowPricePeriods()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        using (await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, court.TennisCourtUnitId), court.Owner.AccessToken,
                   Period(6, "07:00", "11:00", 140_000m)))
        {
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);
        using var response = await Send(client, HttpMethod.Get, $"/api/v1/discovery/courts/{court.Court.Id}/units", user.AccessToken);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var tennis = json.RootElement.EnumerateArray().Single(i => i.GetProperty("id").GetGuid() == court.TennisCourtUnitId);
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
    public async Task DiscoveryList_SportFilter_SkipsVenuesWithoutActiveCourtUnitsOfTheSport()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        foreach (var unitId in new[] { court.TennisCourtUnitId, court.SecondTennisCourtUnitId })
        {
            using var delete = await Send(client, HttpMethod.Delete, $"/api/v1/courts/{court.Court.Id}/units/{unitId}", court.Admin.AccessToken);
            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);
        using var response = await Send(client, HttpMethod.Get, $"/api/v1/discovery/courts?sport_id={Tennis}", user.AccessToken);

        var ids = (await response.Content.ReadFromJsonAsync<List<IdDto>>(AuthApi.Json))!.Select(c => c.Id);
        Assert.DoesNotContain(court.Court.Id, ids);
    }

    // ---- availability ----

    [Fact]
    public async Task Availability_ShowsEachCourtUnitOfTheSport_WithSlotStatesAndPrices()
    {
        using var client = factory.CreateClient();
        // Open 06:00-12:00 and 15:00-22:00 every day (14:00-15:00 closed).
        var court = await ArrangeCourtAsync(factory, client, periods: [("06:00", "12:00"), ("15:00", "22:00")]);
        using (await Send(client, HttpMethod.Post, PeriodsPath(court.Court.Id, court.TennisCourtUnitId), court.Owner.AccessToken,
                   Period((int)Day.DayOfWeek, "17:00", "22:00", 150_000m)))
        {
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);
        await CreateBookingAsync(client, user.AccessToken,
            Body(court.TennisCourtUnitId, VietnamTime(Day, "18:00"), VietnamTime(Day, "19:00")));
        await CreateBookingAsync(client, user.AccessToken,
            Body(court.BadmintonCourtUnitId, VietnamTime(Day, "20:00"), VietnamTime(Day, "21:00")));

        var grid = await GetAvailabilityAsync(client, user.AccessToken, court.Court.Id, Tennis, Day);

        Assert.Equal(Day.ToString("yyyy-MM-dd"), grid.Date);
        Assert.Equal(30, grid.SlotMinutes);
        Assert.Equal(court.Court.Id, grid.Court.Id);
        Assert.Equal(Tennis, grid.Sport.Id);
        // Only the venue's tennis court units, by name.
        Assert.Equal(
            [(court.TennisCourtUnitId, "Tennis 1"), (court.SecondTennisCourtUnitId, "Tennis 2")],
            grid.Units.Select(u => (u.CourtUnitId, u.Name)));
        var first = grid.Units[0];
        Assert.Equal("VND", first.Currency);

        var slots = first.Slots.ToDictionary(s => s.StartsAt);
        Assert.Equal("06:00", first.Slots[0].StartsAt);
        Assert.Equal("22:00", first.Slots[^1].EndsAt);
        Assert.Equal(32, first.Slots.Count); // 06:00-22:00
        Assert.Equal(("free", TennisPrice), (slots["06:00"].Status, slots["06:00"].PricePerHour));
        Assert.Equal("unavailable", slots["12:00"].Status); // between the opening periods
        Assert.Equal("unavailable", slots["14:30"].Status);
        Assert.Equal("booked", slots["18:00"].Status);
        Assert.Equal("booked", slots["18:30"].Status);
        Assert.Equal(("free", 150_000m), (slots["19:00"].Status, slots["19:00"].PricePerHour));
        Assert.Equal(("free", TennisPrice), (slots["16:30"].Status, slots["16:30"].PricePerHour));
        Assert.Equal("free", slots["20:00"].Status); // the badminton booking is on another court unit
        Assert.Equal(DateTime.SpecifyKind(Day.ToDateTime(new TimeOnly(11, 0)), DateTimeKind.Utc), slots["18:00"].StartsAtUtc);

        // The second tennis court unit is not blocked by the first one's booking and has its own (default) price.
        var second = grid.Units[1].Slots.ToDictionary(s => s.StartsAt);
        Assert.Equal(("free", TennisPrice), (second["18:00"].Status, second["18:00"].PricePerHour));
    }

    [Fact]
    public async Task Availability_PastSlotsAreUnavailable_AndClosedDaysHaveNoSlots()
    {
        using var client = factory.CreateClient();
        var today = LocalDate(daysAhead: 0);
        var court = await ArrangeCourtAsync(factory, client, periods: [("00:00", "23:30")], days: [today.DayOfWeek]);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        var todayGrid = await GetAvailabilityAsync(client, user.AccessToken, court.Court.Id, Tennis, today);
        var tomorrowGrid = await GetAvailabilityAsync(client, user.AccessToken, court.Court.Id, Tennis, today.AddDays(1));

        var slots = todayGrid.Units[0].Slots;
        Assert.Equal("unavailable", slots[0].Status); // 00:00 today has passed
        Assert.All(slots.Where(s => s.StartsAtUtc <= DateTime.UtcNow), s => Assert.Equal("unavailable", s.Status));
        Assert.All(tomorrowGrid.Units, u => Assert.Empty(u.Slots));
    }

    [Fact]
    public async Task Availability_ListsOnlyActiveCourtUnitsOfTheSport_AndHidesInactiveVenues()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        using (var delete = await Send(client, HttpMethod.Delete,
                   $"/api/v1/courts/{court.Court.Id}/units/{court.SecondTennisCourtUnitId}", court.Owner.AccessToken))
        {
            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        }

        var user = await AuthApi.RegisterAndLoginAsync(client);

        var tennis = await GetAvailabilityAsync(client, user.AccessToken, court.Court.Id, Tennis, Day);
        var volleyball = await GetAvailabilityAsync(client, user.AccessToken, court.Court.Id, Volleyball, Day);
        Assert.Equal([court.TennisCourtUnitId], tennis.Units.Select(u => u.CourtUnitId));
        Assert.Empty(volleyball.Units);

        await factory.WithDbAsync(async db =>
        {
            (await db.Courts.FindAsync(court.Court.Id))!.SetStatus(CourtStatus.Inactive, DateTime.UtcNow);
            await db.SaveChangesAsync();
        });

        using var hidden = await Send(client, HttpMethod.Get,
            $"{AvailabilityPath(court.Court.Id)}?sport_id={Tennis}&date={Day:yyyy-MM-dd}", user.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Theory]
    [InlineData("?date=2026-12-01", "sport_id")]
    [InlineData("?sport_id=SPORT", "date")]
    [InlineData("?sport_id=SPORT&date=01-12-2026", "date")]
    public async Task Availability_WithMissingOrInvalidQuery_Returns400(string query, string field)
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await Send(client, HttpMethod.Get,
            AvailabilityPath(court.Court.Id) + query.Replace("SPORT", Tennis.ToString()), user.AccessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Availability_UnknownSportOrVenue_Returns404_AndRequiresLogin()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);
        var query = $"?sport_id={Tennis}&date={Day:yyyy-MM-dd}";

        using var unknownSport = await Send(client, HttpMethod.Get,
            $"{AvailabilityPath(court.Court.Id)}?sport_id={Guid.NewGuid()}&date={Day:yyyy-MM-dd}", user.AccessToken);
        using var unknownVenue = await Send(client, HttpMethod.Get, AvailabilityPath(Guid.NewGuid()) + query, user.AccessToken);
        using var anonymous = await client.GetAsync(AvailabilityPath(court.Court.Id) + query);

        Assert.Equal(HttpStatusCode.NotFound, unknownSport.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownVenue.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static async Task<GridDto> GetAvailabilityAsync(HttpClient client, string token, Guid courtId, Guid sportId, DateOnly date)
    {
        using var response = await Send(client, HttpMethod.Get,
            $"{AvailabilityPath(courtId)}?sport_id={sportId}&date={date:yyyy-MM-dd}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GridDto>(AuthApi.Json))!;
    }

    private sealed record PeriodDto(Guid Id, int DayOfWeek, string StartsAt, string EndsAt, decimal PricePerHour);

    private sealed record IdDto(Guid Id);

    private sealed record GridDto(string Date, IdDto Court, IdDto Sport, int SlotMinutes, List<UnitSlotsDto> Units);

    private sealed record UnitSlotsDto(Guid CourtUnitId, string Name, string Currency, List<SlotDto> Slots);

    private sealed record SlotDto(string StartsAt, string EndsAt, DateTime StartsAtUtc, DateTime EndsAtUtc, string Status, decimal PricePerHour);
}
