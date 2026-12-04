using ConCal.Configuration;
using ConCal.Domain;

namespace ConCal.Pipeline.Planning;

/// <summary>
/// Stage 1C guard: a song is eligible only when every credit and album it depends on has already been
/// cached by Stages 1A and 1B. Fully untagged songs depend on nothing and are always eligible.
/// </summary>
internal static class UpstreamDependencyGuard
{
    public static (IReadOnlyList<ClementineSong> Eligible, IReadOnlyList<ClementineSong> Skipped) Partition(
        IReadOnlyList<ClementineSong> pending,
        IReadOnlyDictionary<string, CreditDecomposition> creditCache,
        IReadOnlyDictionary<string, AlbumCuratorResult> albumCache,
        FilteringOptions filtering)
    {
        var eligible = new List<ClementineSong>();
        var skipped = new List<ClementineSong>();

        foreach (var song in pending)
        {
            var ready = PendingWorkPlanner.RequiredCreditKeys(song, filtering).All(creditCache.ContainsKey)
                && (PendingWorkPlanner.RequiredAlbumKey(song) is not { } albumKey || albumCache.ContainsKey(albumKey));

            (ready ? eligible : skipped).Add(song);
        }

        return (eligible, skipped);
    }
}
