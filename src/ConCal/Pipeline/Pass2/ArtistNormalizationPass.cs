using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Observability.Reports;
using Microsoft.Extensions.Options;

namespace ConCal.Pipeline.Pass2;

/// <summary>
/// Pass 2 (Epic FR-8): deterministic artist-name normalization over the stored connections. Reads the artist
/// frequencies (cancellable), computes the rename map with <see cref="ArtistNameNormalizer"/> and applies it in the
/// store's single transaction with <see cref="CancellationToken.None"/>. Makes no LLM calls by construction.
/// </summary>
internal sealed class ArtistNormalizationPass(IConnectionsStore store, IOptions<ConCalOptions> options, TimeProvider time)
{
    public async Task<Pass2Summary> RunAsync(CancellationToken shutdownToken)
    {
        var started = time.GetTimestamp();
        var frequencies = await store.GetArtistNameFrequenciesAsync(shutdownToken).ConfigureAwait(false);
        var result = ArtistNameNormalizer.Normalize(frequencies, options.Value.Normalization);
        var updatedRows = await store.ApplyArtistRenamesAsync(result.RenameMap, CancellationToken.None).ConfigureAwait(false);

        return new Pass2Summary(
            result.DistinctBefore,
            result.MergedVariants,
            result.RenamedVariants,
            result.DistinctAfter,
            updatedRows,
            time.GetElapsedTime(started));
    }
}
