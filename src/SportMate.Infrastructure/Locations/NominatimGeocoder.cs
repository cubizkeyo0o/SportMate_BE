using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportMate.Application.Common;
using SportMate.Application.Locations;

namespace SportMate.Infrastructure.Locations;

public sealed class GeocodingOptions
{
    public const string SectionName = "Geocoding";

    /// <summary>The Nominatim server. The public OpenStreetMap one allows at most one request a second.</summary>
    public string BaseUrl { get; set; } = "https://nominatim.openstreetmap.org/";

    /// <summary>Nominatim's usage policy asks every application to identify itself.</summary>
    public string UserAgent { get; set; } = "SportMate/1.0 (student project)";

    /// <summary>Comma-separated ISO country codes searches are limited to; empty for anywhere.</summary>
    public string CountryCodes { get; set; } = "vn";

    /// <summary>Preferred languages of the returned addresses.</summary>
    public string Language { get; set; } = "vi,en";

    public int MinSecondsBetweenRequests { get; set; } = 1;
}

/// <summary>
/// Geocoding through OpenStreetMap's Nominatim. Requests are spaced out to respect its usage policy (one a second
/// for the public server); this instance is a singleton so the spacing holds for the whole API.
/// </summary>
public sealed class NominatimGeocoder(
    HttpClient http,
    IOptions<GeocodingOptions> options,
    ILogger<NominatimGeocoder> logger) : IGeocoder
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly Stopwatch SinceLastRequest = Stopwatch.StartNew();
    private static bool anyRequestSent;

    private readonly GeocodingOptions settings = options.Value;

    public async Task<IReadOnlyList<GeocodedPlace>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        var path = $"search?format=jsonv2&limit={limit}&q={Uri.EscapeDataString(query)}" + CommonParameters(withCountries: true);
        var places = await GetAsync<List<NominatimPlace>>(path, cancellationToken) ?? [];
        return places.Select(ToPlace).OfType<GeocodedPlace>().ToList();
    }

    public async Task<GeocodedPlace?> ReverseAsync(decimal latitude, decimal longitude, CancellationToken cancellationToken)
    {
        var path = string.Create(CultureInfo.InvariantCulture, $"reverse?format=jsonv2&lat={latitude}&lon={longitude}")
            + CommonParameters(withCountries: false);
        // A place Nominatim cannot name (the open sea) comes back as 200 with an error body: no coordinates.
        var place = await GetAsync<NominatimPlace>(path, cancellationToken);
        return place is null ? null : ToPlace(place);
    }

    private string CommonParameters(bool withCountries)
    {
        var parameters = $"&accept-language={Uri.EscapeDataString(settings.Language)}";
        if (withCountries && !string.IsNullOrWhiteSpace(settings.CountryCodes))
        {
            parameters += $"&countrycodes={Uri.EscapeDataString(settings.CountryCodes)}";
        }

        return parameters;
    }

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            var wait = TimeSpan.FromSeconds(settings.MinSecondsBetweenRequests) - SinceLastRequest.Elapsed;
            if (anyRequestSent && wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, cancellationToken);
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(settings.BaseUrl), path));
            request.Headers.UserAgent.ParseAdd(settings.UserAgent);
            try
            {
                using var response = await http.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Location search answered {StatusCode}.", (int)response.StatusCode);
                    throw Unavailable();
                }

                return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
                && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Location search failed.");
                throw Unavailable();
            }
        }
        finally
        {
            anyRequestSent = true;
            SinceLastRequest.Restart();
            Gate.Release();
        }
    }

    private static GeocodedPlace? ToPlace(NominatimPlace place)
    {
        if (string.IsNullOrWhiteSpace(place.DisplayName)
            || !decimal.TryParse(place.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
            || !decimal.TryParse(place.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
        {
            return null;
        }

        return new GeocodedPlace(
            string.IsNullOrWhiteSpace(place.Name) ? null : place.Name.Trim(),
            place.DisplayName.Trim(),
            latitude,
            longitude);
    }

    private static ServiceUnavailableException Unavailable() =>
        new("Location search is not available right now. Try again in a moment.");

    private sealed record NominatimPlace(
        [property: JsonPropertyName("lat")] string? Lat,
        [property: JsonPropertyName("lon")] string? Lon,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("display_name")] string? DisplayName);
}
