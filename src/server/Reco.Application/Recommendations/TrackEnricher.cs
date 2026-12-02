using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Recommendations;

/// <summary>
/// Annotates suggested tracks with their local Clementine library status and album art (via the
/// provider-agnostic <see cref="IAlbumArtGateway"/>, Epic #83 FR-3.2). Shared by the recommendation and
/// reply-suggestion use cases. Owned by Phase 3B (#3).
/// </summary>
/// <remarks>
/// <see cref="MatchAsync"/> and <see cref="AddAlbumArtAsync"/> are exposed separately so a caller can
/// filter matched tracks (e.g. through the suggestion cache) before paying for album-art lookups.
/// </remarks>
public sealed class TrackEnricher(
    IClementineLibraryGateway library,
    IAlbumArtGateway albumArt,
    IAppSettingsReader settings)
{
    /// <summary>The library match threshold used when the setting is missing or outside [0, 1].</summary>
    public const double DefaultMatchThreshold = 0.75;

    private static readonly SettingKey MatchThresholdKey = SettingKey.Create(AppSettingKeys.ClementineMatchThreshold);

    /// <summary>Matches <paramref name="tracks"/> against the local library, then adds album art.</summary>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<TrackEnrichmentResult> EnrichAsync(
        IReadOnlyList<TrackIdentity> tracks, CancellationToken cancellationToken = default)
    {
        var matched = await MatchAsync(tracks, cancellationToken);
        var withArt = await AddAlbumArtAsync(matched.Tracks, cancellationToken);
        return matched with { Tracks = withArt };
    }

    /// <summary>
    /// Annotates <paramref name="tracks"/> with their library status, leaving album art empty. When the
    /// library cannot be read every track is a discovery suggestion and
    /// <see cref="TrackEnrichmentResult.LibraryUnavailable"/> is <see langword="true"/>.
    /// </summary>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<TrackEnrichmentResult> MatchAsync(
        IReadOnlyList<TrackIdentity> tracks, CancellationToken cancellationToken = default)
    {
        if (tracks.Count == 0)
        {
            return new TrackEnrichmentResult([], LibraryUnavailable: false);
        }

        try
        {
            var inventory = await library.LoadInventoryAsync(cancellationToken);
            var threshold = await GetMatchThresholdAsync(cancellationToken);

            return new TrackEnrichmentResult(
                [.. tracks.Select(track => Annotate(track, FindMatch(track, inventory, threshold)))],
                LibraryUnavailable: false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new TrackEnrichmentResult([.. tracks.Select(track => Annotate(track, match: null))], LibraryUnavailable: true);
        }
    }

    /// <summary>
    /// Fetches the album art of every track in one batch call to the album-art gateway, mapping the
    /// returned URLs back onto the tracks in order. An empty list never reaches the gateway.
    /// </summary>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<IReadOnlyList<EnrichedTrack>> AddAlbumArtAsync(
        IReadOnlyList<EnrichedTrack> tracks, CancellationToken cancellationToken = default)
    {
        if (tracks.Count == 0)
        {
            return [];
        }

        var artUrls = await albumArt.GetAlbumArtUrlsAsync(
            [.. tracks.Select(track => track.ToTrackIdentity())], cancellationToken);

        return [.. tracks.Select((track, i) => track with { AlbumArtUrl = artUrls[i] })];
    }

    private async Task<SimilarityScore> GetMatchThresholdAsync(CancellationToken cancellationToken)
    {
        var configured = await settings.GetDoubleAsync(MatchThresholdKey, DefaultMatchThreshold, cancellationToken);
        return SimilarityScore.From(configured is >= 0.0 and <= 1.0 ? configured : DefaultMatchThreshold);
    }

    private static LocalTrackRecord? FindMatch(
        TrackIdentity track, IReadOnlyList<LocalTrackRecord> inventory, SimilarityScore threshold) =>
        inventory.FirstOrDefault(local => TrackMatchingPolicy.IsMatch(track, local.Track, threshold));

    private static EnrichedTrack Annotate(TrackIdentity track, LocalTrackRecord? match) =>
        new(track.Title, track.Artist, track.Album,
            InLocalLibrary: match is not null,
            FilePath: match?.FilePath,
            DurationSeconds: match?.DurationSeconds,
            AlbumArtUrl: null);
}
