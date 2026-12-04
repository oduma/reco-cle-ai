using ConCal.Abstractions;

namespace ConCal.Llm.Prompts;

/// <summary>Deterministic batch input validation (Epic #96 FR-5). Nulls are rejected, never coalesced.</summary>
internal static class LlmBatchInputValidator
{
    private const string BatchParamName = "batch";

    public static void ValidateCredits(IReadOnlyList<CreditBatchItem> batch)
        => Validate(batch, static item => item.Id, static item => item.RawCredit is not null, "RawCredit");

    public static void ValidateAlbums(IReadOnlyList<AlbumBatchItem> batch)
        => Validate(batch, static item => item.Id, static item => item.RawAlbum is not null, "RawAlbum");

    public static void ValidateTitles(IReadOnlyList<TitleBatchItem> batch)
        => Validate(
            batch,
            static item => item.Id,
            static item => item.Title is not null && item.MainArtists is not null && !item.MainArtists.Contains(null!),
            "Title/MainArtists");

    private static void Validate<T>(
        IReadOnlyList<T> batch,
        Func<T, int> idOf,
        Func<T, bool> hasRequiredFields,
        string requiredFieldsDescription)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(batch);

        var seenIds = new HashSet<int>();
        for (var index = 0; index < batch.Count; index++)
        {
            var item = batch[index] ?? throw Invalid($"Batch item at index {index} is null.");

            if (!hasRequiredFields(item))
            {
                throw Invalid($"Batch item at index {index} has a null {requiredFieldsDescription} value.");
            }

            if (!seenIds.Add(idOf(item)))
            {
                throw Invalid($"Batch item at index {index} duplicates id {idOf(item)}.");
            }
        }
    }

    private static ArgumentException Invalid(string message) => new(message, BatchParamName);
}
