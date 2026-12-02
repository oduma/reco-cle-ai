using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Deezer album-search art gateway (Epic #83 FR-4). Looks up cache misses in parallel, trying
/// <c>"{Artist} {Album}"</c> first (when known) and falling back to <c>"{Artist} {Title}"</c>;
/// final per-track results (including "no art") are cached in the Singleton <see cref="AlbumArtCache"/>.
/// </summary>
/// <remarks>
/// The base URL is read once per batch, before the fan-out, so <see cref="IAppSettingsReader"/> (and the
/// scoped DbContext behind it) is never used concurrently. Every failure except caller cancellation
/// degrades to <see langword="null"/>; response bodies are never logged.
/// </remarks>
internal sealed class DeezerAlbumArtGateway(
    HttpClient httpClient,
    AlbumArtCache cache,
    IAppSettingsReader settings,
    ILogger<DeezerAlbumArtGateway> logger) : IAlbumArtGateway
{
    private static readonly SettingKey BaseUrlKey = SettingKey.Create(AppSettingKeys.DeezerBaseUrl);

    public async Task<IReadOnlyList<string?>> GetAlbumArtUrlsAsync(
        IReadOnlyList<TrackIdentity> tracks,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);

        var results = new string?[tracks.Count];
        List<int> misses = [];
        for (var i = 0; i < tracks.Count; i++)
        {
            var track = tracks[i] ?? throw new ArgumentNullException(nameof(tracks), "Track batch must not contain null elements.");
            if (cache.TryGet(track, out var cached))
            {
                results[i] = cached;
            }
            else
            {
                misses.Add(i);
            }
        }

        if (misses.Count == 0)
        {
            return results;
        }

        var baseUrl = await settings.GetStringAsync(
            BaseUrlKey, SettingDefaults.All[AppSettingKeys.DeezerBaseUrl], cancellationToken);
        baseUrl = baseUrl.Trim().TrimEnd('/');

        var fetched = await Task.WhenAll(misses.Select(i => LookUpAsync(baseUrl, tracks[i], cancellationToken)));
        for (var j = 0; j < misses.Count; j++)
        {
            results[misses[j]] = fetched[j];
        }

        return results;
    }

    private async Task<string?> LookUpAsync(string baseUrl, TrackIdentity track, CancellationToken cancellationToken)
    {
        string? art = null;
        if (track.Album is { } album)
        {
            art = await SearchAsync(baseUrl, $"{track.Artist} {album}", track.Artist, cancellationToken);
        }

        art ??= await SearchAsync(baseUrl, $"{track.Artist} {track.Title}", track.Artist, cancellationToken);

        // A cancelled lookup is never cached, even when it degraded to null before the caller noticed.
        cancellationToken.ThrowIfCancellationRequested();
        cache.Set(track, art);
        return art;
    }

    private async Task<string?> SearchAsync(string baseUrl, string query, string artist, CancellationToken cancellationToken)
    {
        var url = $"{baseUrl}?q={Uri.EscapeDataString(query)}&limit=3";
        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("[Deezer] Album search for {Query} returned HTTP {Status}", query, (int)response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            return SelectCover(json, artist);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Everything except caller cancellation degrades to "no art", including HttpClient timeouts.
            logger.LogWarning("[Deezer] Album search for {Query} failed: {ExceptionType}", query, ex.GetType().Name);
            return null;
        }
    }

    private static string? SelectCover(JsonElement root, string artist)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Array
            || data.GetArrayLength() == 0)
        {
            return null;
        }

        var item = data.EnumerateArray().FirstOrDefault(candidate => IsByArtist(candidate, artist), data[0]);
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return ReadUrl(item, "cover_big") ?? ReadUrl(item, "cover_xl");
    }

    private static bool IsByArtist(JsonElement item, string artist) =>
        item.ValueKind == JsonValueKind.Object
        && item.TryGetProperty("artist", out var artistElement)
        && artistElement.ValueKind == JsonValueKind.Object
        && artistElement.TryGetProperty("name", out var name)
        && name.ValueKind == JsonValueKind.String
        && string.Equals(name.GetString()!.Trim(), artist, StringComparison.OrdinalIgnoreCase);

    private static string? ReadUrl(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;
}
