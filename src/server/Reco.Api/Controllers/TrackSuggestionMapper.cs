using Reco.Api.DTOs;
using Reco.Application.Recommendations.Models;

namespace Reco.Api.Controllers;

/// <summary>Maps Application <see cref="EnrichedTrack"/> read models to the wire <see cref="TrackSuggestion"/> DTO.</summary>
internal static class TrackSuggestionMapper
{
    public static IReadOnlyList<TrackSuggestion> ToSuggestions(IReadOnlyList<EnrichedTrack> tracks) =>
        [.. tracks.Select(t => new TrackSuggestion(
            t.Title, t.Artist, t.Album, t.InLocalLibrary, t.FilePath, t.AlbumArtUrl, t.DurationSeconds))];
}
