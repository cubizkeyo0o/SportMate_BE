using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SportMate.IntegrationTests.Infrastructure;
using static SportMate.IntegrationTests.Infrastructure.BookingApi;

namespace SportMate.IntegrationTests.Bookings;

/// <summary>POST /bookings/batch: several bookings of one venue, all or nothing.</summary>
public sealed class CreateBookingBatchTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private const string BatchPath = BasePath + "/batch";
    private static readonly DateOnly Day = LocalDate();
    private static readonly DateOnly NextDay = LocalDate(daysAhead: 8);

    [Fact]
    public async Task Batch_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var response = await AuthApi.PostAsync(client, BatchPath,
            Batch(Body(court.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00"))));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Batch_CreatesEveryBookingAcrossDaysAndCourts()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await BatchAsync(client, user.AccessToken, Batch(
            Body(court.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00")),
            Body(court.SecondTennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00")),
            Body(court.TennisCourtUnitId, VietnamTime(NextDay, "10:00"), VietnamTime(NextDay, "11:30"))));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var bookings = (await response.Content.ReadFromJsonAsync<List<BookingDto>>(AuthApi.Json))!;
        Assert.Equal(3, bookings.Count);
        Assert.All(bookings, b => Assert.Equal("pending", b.Status));
        Assert.All(bookings, b => Assert.Equal(user.User.Id, b.UserId));
        Assert.Equal(
            [Day.ToString("yyyy-MM-dd"), Day.ToString("yyyy-MM-dd"), NextDay.ToString("yyyy-MM-dd")],
            bookings.Select(b => b.LocalDate));
        Assert.Equal([100_000.00m, 100_000.00m, 150_000.00m], bookings.Select(b => b.TotalPrice));
        Assert.Equal(court.SecondTennisCourtUnitId, bookings[1].CourtUnitId);

        using var mine = await GetAsync(client, user.AccessToken, BasePath + "/me");
        Assert.Equal(3, (await ReadListAsync(mine)).Count);
    }

    [Fact]
    public async Task Batch_WithOneConflict_Returns409AndCreatesNothing()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var other = await AuthApi.RegisterAndLoginAsync(client);
        var user = await AuthApi.RegisterAndLoginAsync(client);
        await CreateBookingAsync(client, other.AccessToken,
            Body(court.TennisCourtUnitId, VietnamTime(NextDay, "10:30"), VietnamTime(NextDay, "11:30")));

        using var response = await BatchAsync(client, user.AccessToken, Batch(
            Body(court.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00")),
            Body(court.TennisCourtUnitId, VietnamTime(NextDay, "10:00"), VietnamTime(NextDay, "11:00"))));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains($"Tennis 1 on {NextDay:yyyy-MM-dd} 10:00", body);
        await factory.WithDbAsync(async db =>
            Assert.False(await db.Bookings.AnyAsync(b => b.UserId == user.User.Id)));
    }

    [Fact]
    public async Task Batch_WithOneInvalidBooking_Returns400ForThatItemAndCreatesNothing()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await BatchAsync(client, user.AccessToken, Batch(
            Body(court.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00")),
            Body(court.TennisCourtUnitId, VietnamTime(NextDay, "12:30"), VietnamTime(NextDay, "15:30"))));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await ErrorsAsync(response);
        Assert.Contains("items[1].starts_at", errors);
        Assert.DoesNotContain("items[0].starts_at", errors);
        await factory.WithDbAsync(async db =>
            Assert.False(await db.Bookings.AnyAsync(b => b.UserId == user.User.Id)));
    }

    [Fact]
    public async Task Batch_WithOverlappingItemsOnOneCourt_Returns400()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await BatchAsync(client, user.AccessToken, Batch(
            Body(court.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00")),
            Body(court.TennisCourtUnitId, VietnamTime(Day, "10:30"), VietnamTime(Day, "11:30"))));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("items[1].starts_at", await ErrorsAsync(response));
    }

    [Fact]
    public async Task Batch_AcrossTwoVenues_Returns400()
    {
        using var client = factory.CreateClient();
        var first = await ArrangeCourtAsync(factory, client);
        var second = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await BatchAsync(client, user.AccessToken, Batch(
            Body(first.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00")),
            Body(second.TennisCourtUnitId, VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00"))));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("items", await ErrorsAsync(response));
    }

    [Fact]
    public async Task Batch_EmptyOrTooLarge_Returns400()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var empty = await BatchAsync(client, user.AccessToken, Batch());
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var many = Enumerable.Range(0, 21)
            .Select(i => Body(court.TennisCourtUnitId, VietnamTime(LocalDate(daysAhead: 7 + i), "10:00"),
                VietnamTime(LocalDate(daysAhead: 7 + i), "11:00")))
            .ToArray();
        using var tooMany = await BatchAsync(client, user.AccessToken, Batch(many));
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
    }

    [Fact]
    public async Task Batch_UnknownCourtUnit_Returns404()
    {
        using var client = factory.CreateClient();
        var user = await AuthApi.RegisterAndLoginAsync(client);

        using var response = await BatchAsync(client, user.AccessToken,
            Batch(Body(Guid.NewGuid(), VietnamTime(Day, "10:00"), VietnamTime(Day, "11:00"))));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static object Batch(params object[] items) => new { items };

    private static Task<HttpResponseMessage> BatchAsync(HttpClient client, string token, object body) =>
        client.SendAsync(AuthApi.Authorized(HttpMethod.Post, BatchPath, token, body));

    /// <summary>The field names of a validation problem's errors.</summary>
    private static async Task<List<string>> ErrorsAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("errors").EnumerateObject().Select(p => p.Name).ToList();
    }
}
