using ConCal.Domain;

namespace ConCal.Pipeline.Planning;

/// <summary>The deterministic Pass 1 work plan for one run.</summary>
/// <param name="LibrarySongs">The library, deduplicated by filename.</param>
/// <param name="PendingSongs">Library songs whose filename is pending, in library order.</param>
/// <param name="OrphanedPending">Pending filenames from the store that are no longer in the library.</param>
/// <param name="Credits">Distinct credits required by the pending songs.</param>
/// <param name="Albums">Distinct albums required by the pending songs.</param>
internal sealed record PendingWorkPlan(
    IReadOnlyList<ClementineSong> LibrarySongs,
    IReadOnlyList<ClementineSong> PendingSongs,
    int OrphanedPending,
    IReadOnlyList<CreditWorkItem> Credits,
    IReadOnlyList<AlbumWorkItem> Albums);
