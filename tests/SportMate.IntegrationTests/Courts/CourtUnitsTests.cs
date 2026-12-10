using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SportMate.Domain.Enums;
using SportMate.Infrastructure.Persistence.Seed;
using SportMate.IntegrationTests.Infrastructure;

namespace SportMate.IntegrationTests.Courts;

/// <summary>
/// Court unit management under /api/v1/courts/{courtId}/units (docs/BUSINESS_RULES.md section 9).
/// </summary>
public sealed class CourtUnitsTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    private static readonly Guid Tennis = SportSeed.Sports.Single(s => s.Slug == "tennis").Id;
    private static readonly Guid Pickleball = SportSeed.Sports.Single(s => s.Slug == "pickleball").Id;
    private static readonly Guid Badminton = SportSeed.Sports.Single(s => s.Slug == "badminton").Id;

    private static string ListPath(Guid courtId) => $"/api/v1/courts/{courtId}/units";

    private static string ItemPath(Guid courtId, Guid courtUnitId) => $"/api/v1/courts/{courtId}/units/{courtUnitId}";

    private static object AddBody(Guid sportId, string name = "Court 1", decimal price = 150_000m, string currency = "VND") =>
        new { name, sport_id = sportId, price_per_hour = price, currency };

    private static object UpdateBody(
        string name = "Court 1", decimal price = 150_000m, string currency = "VND", bool isActive = true) =>
        new { name, price_per_hour = price, currency, is_active = isActive };

    // ---- authorization ----

    [Fact]
    public async Task Endpoints_WithoutToken_Return401()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var unit = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));

        using var list = await client.GetAsync(ListPath(court.Id));
        using var add = await client.PostAsJsonAsync(ListPath(court.Id), AddBody(Tennis, "Court 2"), AuthApi.Json);
        using var update = await client.PutAsJsonAsync(ItemPath(court.Id, unit.Id), UpdateBody(), AuthApi.Json);
        using var delete = await client.DeleteAsync(ItemPath(court.Id, unit.Id));

        Assert.All([list, add, update, delete], r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
    }

    [Theory]
    [InlineData(UserRole.User)]
    [InlineData(UserRole.CourtOwner)] // a CourtOwner who does not own this venue
    public async Task Endpoints_ForNonManagers_Return403AndChangeNothing(UserRole role)
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var unit = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));
        var caller = await CourtApi.LoginWithRoleAsync(factory, client, role);

        using var list = await Send(client, HttpMethod.Get, ListPath(court.Id), caller.AccessToken);
        using var add = await Send(client, HttpMethod.Post, ListPath(court.Id), caller.AccessToken, AddBody(Pickleball, "Court 2"));
        using var update = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), caller.AccessToken, UpdateBody(price: 1m));
        using var delete = await Send(client, HttpMethod.Delete, ItemPath(court.Id, unit.Id), caller.AccessToken);

        Assert.All([list, add, update, delete], r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        await factory.WithDbAsync(async db =>
        {
            var stored = await db.CourtUnits.AsNoTracking().SingleAsync(cu => cu.CourtId == court.Id);
            Assert.Equal(Tennis, stored.SportId);
            Assert.Equal(150_000m, stored.PricePerHour);
            Assert.True(stored.IsActive);
        });
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.CourtOwner)] // the assigned owner
    public async Task Managers_CanListAddUpdateAndDeactivate(UserRole role)
    {
        using var client = factory.CreateClient();
        var (admin, owner, court) = await ArrangeCourtAsync(client);
        var token = role == UserRole.Admin ? admin.AccessToken : owner.AccessToken;

        using var add = await Send(client, HttpMethod.Post, ListPath(court.Id), token, AddBody(Tennis));
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);
        var unit = await ReadAsync(add);
        Assert.Equal(ItemPath(court.Id, unit.Id), add.Headers.Location?.OriginalString);

        using var update = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), token, UpdateBody("Center Court", 200_000m));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await ReadAsync(update);
        Assert.Equal("Center Court", updated.Name);
        Assert.Equal(200_000m, updated.PricePerHour);

        using var delete = await Send(client, HttpMethod.Delete, ItemPath(court.Id, unit.Id), token);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var listed = Assert.Single(await ListAsync(client, token, court.Id));
        Assert.False(listed.IsActive);
        Assert.Equal("Center Court", listed.Name);
    }

    [Fact]
    public async Task UnrelatedAdmin_ManagesAnyVenue()
    {
        using var client = factory.CreateClient();
        var (_, _, court) = await ArrangeCourtAsync(client);
        var otherAdmin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);

        using var add = await Send(client, HttpMethod.Post, ListPath(court.Id), otherAdmin.AccessToken, AddBody(Tennis));

        Assert.Equal(HttpStatusCode.Created, add.StatusCode);
    }

    [Fact]
    public async Task DemotedOwner_ImmediatelyGets403()
    {
        using var client = factory.CreateClient();
        var (_, owner, court) = await ArrangeCourtAsync(client);
        var unit = await AddAsync(client, owner.AccessToken, court.Id, AddBody(Tennis));

        await factory.ChangeRoleAsync(owner.User.Id, UserRole.User);

        using var list = await Send(client, HttpMethod.Get, ListPath(court.Id), owner.AccessToken);
        using var update = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), owner.AccessToken, UpdateBody(price: 1m));
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task SuspendedOwner_IsRejectedWith401()
    {
        using var client = factory.CreateClient();
        var (_, owner, court) = await ArrangeCourtAsync(client);

        await factory.SuspendAsync(owner.User.Id);

        using var add = await Send(client, HttpMethod.Post, ListPath(court.Id), owner.AccessToken, AddBody(Tennis));
        Assert.Equal(HttpStatusCode.Unauthorized, add.StatusCode);
        await factory.WithDbAsync(async db => Assert.False(await db.CourtUnits.AnyAsync(cu => cu.CourtId == court.Id)));
    }

    [Fact]
    public async Task OwnershipCannotBeSpoofedThroughTheBody()
    {
        using var client = factory.CreateClient();
        var (admin, owner, court) = await ArrangeCourtAsync(client);
        var otherOwner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var otherCourt = await CourtApi.CreateCourtAsync(client, admin.AccessToken, otherOwner.User.Id);

        // Another owner claiming ownership or naming their own venue in the body is still refused.
        using var spoof = await Send(client, HttpMethod.Post, ListPath(court.Id), otherOwner.AccessToken, new
        {
            name = "Court 1", sport_id = Tennis, price_per_hour = 1m, currency = "VND",
            owner_id = otherOwner.User.Id, court_id = otherCourt.Id
        });
        Assert.Equal(HttpStatusCode.Forbidden, spoof.StatusCode);

        // The real owner naming another venue in the body only affects the venue in the path.
        using var own = await Send(client, HttpMethod.Post, ListPath(court.Id), owner.AccessToken, new
        {
            name = "Court 1", sport_id = Tennis, price_per_hour = 1m, currency = "VND", court_id = otherCourt.Id
        });
        Assert.Equal(HttpStatusCode.Created, own.StatusCode);
        await factory.WithDbAsync(async db =>
        {
            Assert.True(await db.CourtUnits.AnyAsync(cu => cu.CourtId == court.Id && cu.SportId == Tennis));
            Assert.False(await db.CourtUnits.AnyAsync(cu => cu.CourtId == otherCourt.Id));
        });
    }

    [Fact]
    public async Task CourtUnitOfAnotherVenue_CannotBeManagedThroughThisVenue()
    {
        using var client = factory.CreateClient();
        var (admin, owner, court) = await ArrangeCourtAsync(client);
        var otherCourt = await CourtApi.CreateCourtAsync(client, admin.AccessToken, owner.User.Id);
        var foreign = await AddAsync(client, admin.AccessToken, otherCourt.Id, AddBody(Tennis));

        using var update = await Send(client, HttpMethod.Put, ItemPath(court.Id, foreign.Id), owner.AccessToken, UpdateBody(price: 1m));
        using var delete = await Send(client, HttpMethod.Delete, ItemPath(court.Id, foreign.Id), owner.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode); // idempotent, but changes nothing
        var stored = await StoredAsync(foreign.Id);
        Assert.True(stored.IsActive);
        Assert.Equal(150_000m, stored.PricePerHour);
    }

    // ---- not found ----

    [Fact]
    public async Task UnknownVenue_Returns404()
    {
        using var client = factory.CreateClient();
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var missing = Guid.NewGuid();

        using var list = await Send(client, HttpMethod.Get, ListPath(missing), admin.AccessToken);
        using var add = await Send(client, HttpMethod.Post, ListPath(missing), admin.AccessToken, AddBody(Tennis));
        using var update = await Send(client, HttpMethod.Put, ItemPath(missing, Guid.NewGuid()), admin.AccessToken, UpdateBody());
        using var delete = await Send(client, HttpMethod.Delete, ItemPath(missing, Guid.NewGuid()), admin.AccessToken);

        Assert.All([list, add, update, delete], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task UnknownSportOrCourtUnit_Returns404()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        using var add = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(Guid.NewGuid()));
        using var update = await Send(client, HttpMethod.Put, ItemPath(court.Id, Guid.NewGuid()), admin.AccessToken, UpdateBody());

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
    }

    // ---- add ----

    [Fact]
    public async Task Add_PersistsActiveCourtUnitWithServerTimestamps()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var before = DateTime.UtcNow;

        using var response = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, new
        {
            name = "  Court 1  ",
            sport_id = Tennis,
            price_per_hour = 150_000.50m,
            currency = "vnd",
            is_active = false,
            created_at_utc = "2000-01-01T00:00:00Z",
            updated_at_utc = "2000-01-01T00:00:00Z"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.Equal("Court 1", body.Name);
        Assert.Equal(new SportDto(Tennis, "Tennis", "tennis", true), body.Sport);
        Assert.Equal(150_000.50m, body.PricePerHour);
        Assert.Equal("VND", body.Currency);
        Assert.True(body.IsActive);
        Assert.InRange(body.CreatedAtUtc, before, DateTime.UtcNow);
        Assert.Equal(body.CreatedAtUtc, body.UpdatedAtUtc);
        var stored = await StoredAsync(body.Id);
        Assert.Equal(court.Id, stored.CourtId);
        Assert.Equal("Court 1", stored.Name);
        Assert.Equal(150_000.50m, stored.PricePerHour);
        Assert.Equal("VND", stored.Currency);
        Assert.True(stored.IsActive);
    }

    [Fact]
    public async Task Add_AcceptsZeroPrice()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        using var response = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(Tennis, price: 0m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(0m, (await ReadAsync(response)).PricePerHour);
    }

    [Theory]
    [InlineData("Court 1", -1, "VND", "price_per_hour")]
    [InlineData("Court 1", 10.123, "VND", "price_per_hour")]
    [InlineData("Court 1", 100000000, "VND", "price_per_hour")]
    [InlineData("Court 1", 1, "VN", "currency")]
    [InlineData("Court 1", 1, "VNDX", "currency")]
    [InlineData("Court 1", 1, "12A", "currency")]
    [InlineData("Court 1", 1, "", "currency")]
    [InlineData("   ", 1, "VND", "name")]
    public async Task Add_WithInvalidField_Returns400(string name, double price, string currency, string field)
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        using var response = await Send(
            client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(Tennis, name, (decimal)price, currency));

        await CreateCourtTests.AssertValidationErrorAsync(response, field);
        await factory.WithDbAsync(async db => Assert.False(await db.CourtUnits.AnyAsync(cu => cu.CourtId == court.Id)));
    }

    [Fact]
    public async Task Add_NameLongerThan100Characters_Returns400()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        using var response = await Send(
            client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(Tennis, new string('a', 101)));

        await CreateCourtTests.AssertValidationErrorAsync(response, "name");
    }

    [Fact]
    public async Task Add_WithoutRequiredFields_Returns400()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        using var response = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ValidationProblemDetails>();
        Assert.Equal(["currency", "name", "price_per_hour", "sport_id"], problem!.Errors.Keys.Order());
    }

    [Fact]
    public async Task Add_InactiveSport_Returns400()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var inactive = await factory.AddSportAsync(isActive: false);

        using var response = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(inactive.Id));

        await CreateCourtTests.AssertValidationErrorAsync(response, "sport_id");
        await factory.WithDbAsync(async db => Assert.False(await db.CourtUnits.AnyAsync(cu => cu.CourtId == court.Id)));
    }

    [Fact]
    public async Task Add_DuplicateName_Returns409_IgnoringCase_EvenWhenExistingIsInactive()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var first = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis, "Court 1"));

        using var duplicate = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(Badminton, "COURT 1"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        using (await Send(client, HttpMethod.Delete, ItemPath(court.Id, first.Id), admin.AccessToken))
        {
        }

        using var afterDeactivate = await Send(client, HttpMethod.Post, ListPath(court.Id), admin.AccessToken, AddBody(Tennis, "Court 1"));
        Assert.Equal(HttpStatusCode.Conflict, afterDeactivate.StatusCode);
        await factory.WithDbAsync(async db => Assert.Equal(1, await db.CourtUnits.CountAsync(cu => cu.CourtId == court.Id)));
    }

    [Fact]
    public async Task Venue_CanHaveSeveralCourtUnitsOfTheSameSport_AndNamesAreOnlyUniquePerVenue()
    {
        using var client = factory.CreateClient();
        var (admin, owner, court) = await ArrangeCourtAsync(client);
        var secondCourt = await CourtApi.CreateCourtAsync(client, admin.AccessToken, owner.User.Id);

        await AddAsync(client, admin.AccessToken, court.Id, AddBody(Badminton, "Court 2"));
        await AddAsync(client, admin.AccessToken, court.Id, AddBody(Badminton, "Court 1"));
        await AddAsync(client, admin.AccessToken, court.Id, AddBody(Pickleball, "Pickleball A"));
        await AddAsync(client, admin.AccessToken, secondCourt.Id, AddBody(Tennis, "Court 1"));

        var units = await ListAsync(client, admin.AccessToken, court.Id);
        Assert.Equal(["Court 1", "Court 2", "Pickleball A"], units.Select(u => u.Name));
        Assert.Equal(["Badminton", "Badminton", "Pickleball"], units.Select(u => u.Sport.Name));
        Assert.All(units, u => Assert.True(u.IsActive));
        Assert.Single(await ListAsync(client, admin.AccessToken, secondCourt.Id));
    }

    // ---- update ----

    [Fact]
    public async Task Update_ChangesNamePriceAndCurrency_KeepingSportAndCreatedAt()
    {
        using var client = factory.CreateClient();
        var (admin, owner, court) = await ArrangeCourtAsync(client);
        var created = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));

        using var response = await Send(client, HttpMethod.Put, ItemPath(court.Id, created.Id), owner.AccessToken, new
        {
            name = "Court A",
            sport_id = Badminton, // the sport cannot be changed; ignored
            price_per_hour = 0m,
            currency = "usd",
            is_active = true,
            created_at_utc = "2000-01-01T00:00:00Z",
            updated_at_utc = "2000-01-01T00:00:00Z"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await ReadAsync(response);
        Assert.Equal("Court A", updated.Name);
        Assert.Equal(Tennis, updated.Sport.Id);
        Assert.Equal(0m, updated.PricePerHour);
        Assert.Equal("USD", updated.Currency);
        Assert.Equal(created.CreatedAtUtc, updated.CreatedAtUtc);
        Assert.True(updated.UpdatedAtUtc > created.UpdatedAtUtc);
    }

    [Fact]
    public async Task Update_WithSameValues_IsANoOp()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var created = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));

        using var response = await Send(client, HttpMethod.Put, ItemPath(court.Id, created.Id), admin.AccessToken, UpdateBody());

        Assert.Equal(created, await ReadAsync(response));
    }

    [Fact]
    public async Task Update_ToTheNameOfAnotherCourtUnit_Returns409_ButChangingOnlyCaseOfItsOwnNameWorks()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var first = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis, "Court 1"));
        await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis, "Court 2"));

        using var clash = await Send(client, HttpMethod.Put, ItemPath(court.Id, first.Id), admin.AccessToken, UpdateBody("court 2"));
        using var ownCase = await Send(client, HttpMethod.Put, ItemPath(court.Id, first.Id), admin.AccessToken, UpdateBody("COURT 1"));

        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ownCase.StatusCode);
        Assert.Equal("COURT 1", (await StoredAsync(first.Id)).Name);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("price_per_hour")]
    [InlineData("currency")]
    [InlineData("is_active")]
    public async Task Update_WithMissingField_Returns400(string missing)
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var unit = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));
        var body = new Dictionary<string, object?>
        {
            ["name"] = "Court 1", ["price_per_hour"] = 1m, ["currency"] = "VND", ["is_active"] = true
        };
        body.Remove(missing);

        using var response = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), admin.AccessToken, body);

        await CreateCourtTests.AssertValidationErrorAsync(response, missing);
    }

    [Fact]
    public async Task Update_CanReactivateWhenSportIsActive()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var unit = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));
        using (await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), admin.AccessToken, UpdateBody(isActive: false)))
        {
        }

        using var response = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), admin.AccessToken, UpdateBody(isActive: true));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await ReadAsync(response)).IsActive);
    }

    [Fact]
    public async Task Update_CannotReactivateWhileSportIsInactive_ButPriceAndDeactivationStillWork()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);
        var sport = await factory.AddSportAsync();
        var unit = await AddAsync(client, admin.AccessToken, court.Id, AddBody(sport.Id));
        await factory.SetSportActiveAsync(sport.Id, false);

        // The court unit stays active after the sport is deactivated; its price can change.
        using var priceChange = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), admin.AccessToken, UpdateBody(price: 90_000m));
        Assert.Equal(HttpStatusCode.OK, priceChange.StatusCode);
        var afterPrice = await ReadAsync(priceChange);
        Assert.True(afterPrice.IsActive);
        Assert.False(afterPrice.Sport.IsActive);

        using var deactivate = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), admin.AccessToken,
            UpdateBody(price: 90_000m, isActive: false));
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        Assert.False((await ReadAsync(deactivate)).IsActive);

        using var reactivate = await Send(client, HttpMethod.Put, ItemPath(court.Id, unit.Id), admin.AccessToken,
            UpdateBody(price: 80_000m, isActive: true));
        await CreateCourtTests.AssertValidationErrorAsync(reactivate, "is_active");
        var stored = await StoredAsync(unit.Id);
        Assert.False(stored.IsActive);
        Assert.Equal(90_000m, stored.PricePerHour);
    }

    // ---- delete (deactivate) ----

    [Fact]
    public async Task Delete_DeactivatesButKeepsTheRow_AndIsIdempotent()
    {
        using var client = factory.CreateClient();
        var (admin, owner, court) = await ArrangeCourtAsync(client);
        var created = await AddAsync(client, admin.AccessToken, court.Id, AddBody(Tennis));

        using var first = await Send(client, HttpMethod.Delete, ItemPath(court.Id, created.Id), owner.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        var afterFirst = await StoredAsync(created.Id);
        Assert.False(afterFirst.IsActive);
        Assert.Equal(created.CreatedAtUtc, afterFirst.CreatedAtUtc);
        Assert.True(afterFirst.UpdatedAtUtc > created.UpdatedAtUtc);

        using var second = await Send(client, HttpMethod.Delete, ItemPath(court.Id, created.Id), owner.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(afterFirst.UpdatedAtUtc, (await StoredAsync(created.Id)).UpdatedAtUtc);

        await factory.WithDbAsync(async db => Assert.True(await db.Sports.AnyAsync(s => s.Id == Tennis && s.IsActive)));
        var listed = Assert.Single(await ListAsync(client, admin.AccessToken, court.Id));
        Assert.False(listed.IsActive);
        Assert.True(listed.Sport.IsActive);
    }

    [Fact]
    public async Task Delete_CourtUnitThatDoesNotExist_Returns204()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        using var unknown = await Send(client, HttpMethod.Delete, ItemPath(court.Id, Guid.NewGuid()), admin.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);
    }

    [Fact]
    public async Task List_WithNoCourtUnits_ReturnsEmptyArray()
    {
        using var client = factory.CreateClient();
        var (admin, _, court) = await ArrangeCourtAsync(client);

        Assert.Empty(await ListAsync(client, admin.AccessToken, court.Id));
    }

    // ---- helpers ----

    private async Task<(AuthApi.AuthDto Admin, AuthApi.AuthDto Owner, CourtApi.CourtDto Court)> ArrangeCourtAsync(
        HttpClient client)
    {
        var admin = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.Admin);
        var owner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);
        var court = await CourtApi.CreateCourtAsync(client, admin.AccessToken, owner.User.Id);
        return (admin, owner, court);
    }

    private static Task<HttpResponseMessage> Send(
        HttpClient client, HttpMethod method, string path, string token, object? body = null) =>
        client.SendAsync(AuthApi.Authorized(method, path, token, body));

    private static async Task<CourtUnitDto> AddAsync(HttpClient client, string token, Guid courtId, object body)
    {
        using var response = await Send(client, HttpMethod.Post, ListPath(courtId), token, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync(response);
    }

    private static async Task<List<CourtUnitDto>> ListAsync(HttpClient client, string token, Guid courtId)
    {
        using var response = await Send(client, HttpMethod.Get, ListPath(courtId), token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<CourtUnitDto>>(AuthApi.Json))!;
    }

    private static async Task<CourtUnitDto> ReadAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<CourtUnitDto>(AuthApi.Json))!;

    private async Task<SportMate.Domain.Entities.CourtUnit> StoredAsync(Guid courtUnitId)
    {
        SportMate.Domain.Entities.CourtUnit? stored = null;
        await factory.WithDbAsync(async db => stored = await db.CourtUnits.AsNoTracking().SingleAsync(cu => cu.Id == courtUnitId));
        return stored!;
    }

    private sealed record SportDto(Guid Id, string Name, string Slug, bool IsActive);

    private sealed record CourtUnitDto(
        Guid Id,
        string Name,
        SportDto Sport,
        decimal PricePerHour,
        string Currency,
        bool IsActive,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc);
}
