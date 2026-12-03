namespace ConCal.Abstractions;

/// <summary>
/// Batched LLM port. Frozen contract (CN-1).
/// Correlation (CN-2): batch <c>Id</c>s are caller-assigned and unique within one batch; the gateway returns at most
/// one result item per input <c>Id</c>, an omitted <c>Id</c> means "no result", and callers must not rely on order.
/// Each call returns an <see cref="LlmBatchResult{TItem}"/> on success or throws <see cref="LlmBatchException"/>
/// once retries are exhausted or the failure is permanent (CN-3).
/// </summary>
public interface IConCalLlmGateway
{
    /// <summary>Decomposes raw artist credits into primary and featured artists.</summary>
    Task<LlmBatchResult<CreditBatchResultItem>> DecomposeCreditsAsync(IReadOnlyList<CreditBatchItem> batch, CancellationToken cancellationToken = default);

    /// <summary>Identifies the curators of compilation albums from their raw album names.</summary>
    Task<LlmBatchResult<AlbumBatchResultItem>> ExtractAlbumCuratorsAsync(IReadOnlyList<AlbumBatchItem> batch, CancellationToken cancellationToken = default);

    /// <summary>Extracts featured artists and remixers from song titles.</summary>
    Task<LlmBatchResult<TitleBatchResultItem>> ExtractTitleArtistsAsync(IReadOnlyList<TitleBatchItem> batch, CancellationToken cancellationToken = default);
}
