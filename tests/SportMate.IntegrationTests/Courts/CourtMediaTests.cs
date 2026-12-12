using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using SportMate.Domain.Enums;
using SportMate.IntegrationTests.Infrastructure;
using static SportMate.IntegrationTests.Infrastructure.BookingApi;

namespace SportMate.IntegrationTests.Courts;

/// <summary>Photos and videos of venues and court units: management, file serving and discovery.</summary>
public sealed class CourtMediaTests(SportMateApiFactory factory) : IClassFixture<SportMateApiFactory>
{
    // The smallest valid file headers of each accepted format, followed by filler bytes.
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 5, 6, 7];
    private static readonly byte[] WebP = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 9];

    [Fact]
    public async Task Owner_UploadsAPhoto_ThatEveryoneSeesInDiscoveryAndCanDownload()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var upload = await UploadAsync(client, court.Owner.AccessToken, court.Court.Id, Png, caption: "Main hall");

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var media = await ReadAsync(upload);
        Assert.Equal("image", media.GetProperty("kind").GetString());
        Assert.Equal("Main hall", media.GetProperty("caption").GetString());
        Assert.Equal(JsonValueKind.Null, media.GetProperty("court_unit_id").ValueKind);
        var url = media.GetProperty("url").GetString()!;
        Assert.Matches("^/api/v1/media/[0-9a-f]{32}\\.png$", url);

        // The file is public, like discovery.
        using var anonymous = factory.CreateClient();
        using var file = await anonymous.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await file.Content.ReadAsByteArrayAsync());

        using var venue = await anonymous.GetAsync($"/api/v1/discovery/courts/{court.Court.Id}");
        var venueMedia = (await ReadAsync(venue)).GetProperty("media");
        Assert.Equal(1, venueMedia.GetArrayLength());
        Assert.Equal(url, venueMedia[0].GetProperty("url").GetString());
    }

    [Fact]
    public async Task CourtUnitMedia_AreListedWithTheirCourtUnitInDiscovery()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var token = court.Owner.AccessToken;

        using var jpeg = await UploadAsync(client, token, court.Court.Id, Jpeg, court.TennisCourtUnitId);
        using var webp = await UploadAsync(client, token, court.Court.Id, WebP, court.TennisCourtUnitId);
        Assert.Equal(HttpStatusCode.Created, jpeg.StatusCode);
        Assert.Equal(HttpStatusCode.Created, webp.StatusCode);
        Assert.EndsWith(".webp", (await ReadAsync(webp)).GetProperty("url").GetString());

        using var units = await client.GetAsync($"/api/v1/discovery/courts/{court.Court.Id}/units");
        var tennis = (await ReadAsync(units)).EnumerateArray()
            .Single(u => u.GetProperty("id").GetGuid() == court.TennisCourtUnitId);
        Assert.Equal(2, tennis.GetProperty("media").GetArrayLength());
        Assert.EndsWith(".jpg", tennis.GetProperty("media")[0].GetProperty("url").GetString());

        // Court unit media are not the venue's own.
        using var venue = await client.GetAsync($"/api/v1/discovery/courts/{court.Court.Id}");
        Assert.Equal(0, (await ReadAsync(venue)).GetProperty("media").GetArrayLength());
    }

    [Fact]
    public async Task Upload_RejectsFilesThatAreNotPhotosOrTooLarge()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var text = await UploadAsync(client, court.Owner.AccessToken, court.Court.Id, "not an image"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, text.StatusCode);
        Assert.Contains("JPEG, PNG and WebP", await text.Content.ReadAsStringAsync());

        var large = new byte[5 * 1024 * 1024 + 1];
        Png.CopyTo(large, 0);
        using var tooLarge = await UploadAsync(client, court.Owner.AccessToken, court.Court.Id, large);
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        Assert.Contains("5 MB", await tooLarge.Content.ReadAsStringAsync());

        // Nothing was stored.
        Assert.False(Directory.Exists(factory.MediaRoot) && Directory.EnumerateFiles(factory.MediaRoot).Any(
            f => new FileInfo(f).Length > 5 * 1024 * 1024));
    }

    [Fact]
    public async Task Media_AreManagedOnlyByAdminAndTheVenuesOwner()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var user = await AuthApi.RegisterAndLoginAsync(client);
        var otherOwner = await CourtApi.LoginWithRoleAsync(factory, client, UserRole.CourtOwner);

        using var asUser = await UploadAsync(client, user.AccessToken, court.Court.Id, Png);
        using var asOtherOwner = await UploadAsync(client, otherOwner.AccessToken, court.Court.Id, Png);
        using var asAdmin = await UploadAsync(client, court.Admin.AccessToken, court.Court.Id, Png);
        using var anonymous = await client.PostAsync($"/api/v1/courts/{court.Court.Id}/media", Form(Png, null, null));

        Assert.Equal(HttpStatusCode.Forbidden, asUser.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asOtherOwner.StatusCode);
        Assert.Equal(HttpStatusCode.Created, asAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task ACourtUnitOfAnotherVenue_IsNotFound()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var other = await ArrangeCourtAsync(factory, client);

        using var response = await UploadAsync(
            client, court.Owner.AccessToken, court.Court.Id, Png, other.TennisCourtUnitId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=10")]
    [InlineData("https://m.youtube.com/shorts/dQw4w9WgXcQ")]
    public async Task VideoLinks_AreStoredAsTheCanonicalYouTubeLink(string link)
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var response = await AddVideoAsync(client, court.Owner.AccessToken, court.Court.Id, link);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var media = await ReadAsync(response);
        Assert.Equal("video", media.GetProperty("kind").GetString());
        Assert.Equal("https://www.youtube.com/watch?v=dQw4w9WgXcQ", media.GetProperty("url").GetString());
        Assert.Equal("https://img.youtube.com/vi/dQw4w9WgXcQ/hqdefault.jpg", media.GetProperty("thumbnail_url").GetString());
    }

    [Theory]
    [InlineData("https://vimeo.com/123456")]
    [InlineData("https://www.youtube.com/watch?v=short")]
    [InlineData("")]
    public async Task OtherVideoLinks_AreRejected(string link)
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);

        using var response = await AddVideoAsync(client, court.Owner.AccessToken, court.Court.Id, link);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AVenueHoldsAtMostTwentyItems()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        for (var i = 0; i < 20; i++)
        {
            using var added = await AddVideoAsync(client, court.Owner.AccessToken, court.Court.Id, "https://youtu.be/dQw4w9WgXcQ");
            Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        }

        using var tooMany = await AddVideoAsync(client, court.Owner.AccessToken, court.Court.Id, "https://youtu.be/dQw4w9WgXcQ");
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);

        // A court unit has its own allowance.
        using var unit = await AddVideoAsync(
            client, court.Owner.AccessToken, court.Court.Id, "https://youtu.be/dQw4w9WgXcQ", court.TennisCourtUnitId);
        Assert.Equal(HttpStatusCode.Created, unit.StatusCode);
    }

    [Fact]
    public async Task MovingFirst_MakesAPhotoTheCover_AndDeletingRemovesItsFile()
    {
        using var client = factory.CreateClient();
        var court = await ArrangeCourtAsync(factory, client);
        var token = court.Owner.AccessToken;
        using var first = await UploadAsync(client, token, court.Court.Id, Png);
        using var second = await UploadAsync(client, token, court.Court.Id, Jpeg);
        var firstMedia = await ReadAsync(first);
        var secondId = (await ReadAsync(second)).GetProperty("id").GetGuid();

        using var moved = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Post, $"/api/v1/courts/{court.Court.Id}/media/{secondId}/move-first", token));
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        using var list = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Get, $"/api/v1/courts/{court.Court.Id}/media", token));
        Assert.Equal(secondId, (await ReadAsync(list))[0].GetProperty("id").GetGuid());

        var firstId = firstMedia.GetProperty("id").GetGuid();
        using var deleted = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Delete, $"/api/v1/courts/{court.Court.Id}/media/{firstId}", token));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var file = await client.GetAsync(firstMedia.GetProperty("url").GetString());
        Assert.Equal(HttpStatusCode.NotFound, file.StatusCode);
        using var again = await client.SendAsync(AuthApi.Authorized(
            HttpMethod.Delete, $"/api/v1/courts/{court.Court.Id}/media/{firstId}", token));
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Theory]
    [InlineData("..%2Fappsettings.json")]
    [InlineData("notakey.png")]
    [InlineData("0123456789abcdef0123456789abcdef.exe")]
    public async Task FilesOutsideTheStore_AreNotFound(string key)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/v1/media/{key}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static Task<HttpResponseMessage> UploadAsync(
        HttpClient client, string token, Guid courtId, byte[] content, Guid? courtUnitId = null, string? caption = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/courts/{courtId}/media")
        {
            Content = Form(content, courtUnitId, caption)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }

    private static MultipartFormDataContent Form(byte[] content, Guid? courtUnitId, string? caption)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        // The declared type is ignored: the format is recognised from the bytes.
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", "photo.bin");
        if (courtUnitId is not null)
        {
            form.Add(new StringContent(courtUnitId.Value.ToString()), "court_unit_id");
        }

        if (caption is not null)
        {
            form.Add(new StringContent(caption), "caption");
        }

        return form;
    }

    private static Task<HttpResponseMessage> AddVideoAsync(
        HttpClient client, string token, Guid courtId, string url, Guid? courtUnitId = null) =>
        client.SendAsync(AuthApi.Authorized(
            HttpMethod.Post, $"/api/v1/courts/{courtId}/media/videos", token,
            new { url, court_unit_id = courtUnitId }));

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }
}
