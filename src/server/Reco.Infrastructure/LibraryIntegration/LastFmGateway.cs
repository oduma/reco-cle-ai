using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Last.fm album-art gateway (Epic #3 FR-4.3), ported from the legacy <c>LastFmGatewayService</c>.
/// Tries <c>album.getInfo</c> when the album is known, then <c>track.getInfo</c>; results (including
/// "no art") are cached in the Singleton <see cref="LastFmArtCache"/>.
/// </summary>
/// <remarks>
/// Security: the API key travels only in the request URL and is never logged (log lines carry the
/// method, artist and title only).
/// </remarks>
internal sealed class LastFmGateway(
    HttpClient httpClient,
    LastFmArtCache cache,
    IAppSettingsReader settings,
    ILogger<LastFmGateway> logger) : ILastFmGateway
{
    private static readonly SettingKey ApiKeyKey = SettingKey.Create(AppSettingKeys.LastFmApiKey);
    private static readonly SettingKey BaseUrlKey = SettingKey.Create(AppSettingKeys.LastFmBaseUrl);
    private static readonly string[] PreferredSizes = ["extralarge", "large", "medium"];

    public async Task<string?> GetAlbumArtUrlAsync(TrackIdentity track, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(track);

        var cacheKey = $"{track.Artist}|{track.Title}";
        if (cache.TryGet(cacheKey, out var cached))
        {
            return cached;
        }

        var apiKey = await settings.GetStringAsync(ApiKeyKey, string.Empty, cancellationToken);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("[LastFm] LASTFM_API_KEY is not configured — album art will be unavailable.");
            return null;
        }

        var baseUrl = await settings.GetStringAsync(
            BaseUrlKey, SettingDefaults.All[AppSettingKeys.LastFmBaseUrl], cancellationToken);
        var endpoint = (BaseUrl: baseUrl, ApiKey: apiKey);

        string? art = null;
        if (track.Album is { } album)
        {
            art = await FetchArtAsync(endpoint, "album.getInfo", track.Artist, ("album", album), ["album", "image"], cancellationToken);
        }

        art ??= await FetchArtAsync(endpoint, "track.getInfo", track.Artist, ("track", track.Title), ["track", "album", "image"], cancellationToken);

        cache.Set(cacheKey, art);
        return art;
    }

    private async Task<string?> FetchArtAsync(
        (string BaseUrl, string ApiKey) endpoint,
        string method,
        string artist,
        (string Key, string Value) subject,
        string[] imagePath,
        CancellationToken cancellationToken)
    {
        var url = $"{endpoint.BaseUrl.TrimEnd('/')}/?method={method}"
            + $"&artist={Uri.EscapeDataString(artist)}"
            + $"&{subject.Key}={Uri.EscapeDataString(subject.Value)}"
            + $"&api_key={Uri.EscapeDataString(endpoint.ApiKey)}&format=json";

        try
        {
            logger.LogDebug("[LastFm] {Method} → artist={Artist} {Key}={Value}", method, artist, subject.Key, subject.Value);
            var json = await httpClient.GetFromJsonAsync<JsonElement>(url, cancellationToken);

            if (TryGetObjectProperty(json, "error", out _))
            {
                return null;
            }

            var images = json;
            foreach (var segment in imagePath)
            {
                if (!TryGetObjectProperty(images, segment, out images))
                {
                    return null;
                }
            }

            return BestImage(images);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Everything except caller cancellation degrades to "no art", including HttpClient timeouts.
            logger.LogWarning(ex, "[LastFm] {Method} failed for {Artist} / {Value}", method, artist, subject.Value);
            return null;
        }
    }

    private static string? BestImage(JsonElement images)
    {
        if (images.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var bySize = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var image in images.EnumerateArray())
        {
            var url = ReadString(image, "#text");
            if (!string.IsNullOrWhiteSpace(url))
            {
                bySize[ReadString(image, "size")] = url;
            }
        }

        foreach (var size in PreferredSizes)
        {
            if (bySize.TryGetValue(size, out var url))
            {
                return url;
            }
        }

        return null;
    }

    private static string ReadString(JsonElement element, string name) =>
        TryGetObjectProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : string.Empty;

    private static bool TryGetObjectProperty(JsonElement element, string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value);
    }
}
