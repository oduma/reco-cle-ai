using System.Collections.Concurrent;
using ConCal.Abstractions;

namespace ConCal.Tests.Integration.TestSupport;

/// <summary>The three LLM prompts of the pipeline.</summary>
public enum GatewayOperation
{
    /// <summary>Prompt 1 (Stage 1A): credit decomposition.</summary>
    Credits,

    /// <summary>Prompt 2 (Stage 1B): album curators.</summary>
    Albums,

    /// <summary>Prompt 3 (Stage 1C): title artists.</summary>
    Titles,
}

/// <summary>One recorded gateway call.</summary>
/// <param name="Operation">Which prompt was called.</param>
/// <param name="Ordinal">1-based call number within <paramref name="Operation"/>.</param>
/// <param name="Inputs">The raw credits, raw albums or titles, in Id order.</param>
/// <param name="MainArtists">Prompt 3 only: the Tier 1 main artists given as context per title (empty otherwise).</param>
/// <param name="StdoutAtCall">The run's stdout as it was when the call was made.</param>
internal sealed record GatewayCall(
    GatewayOperation Operation,
    int Ordinal,
    IReadOnlyList<string> Inputs,
    IReadOnlyList<IReadOnlyList<string>> MainArtists,
    string StdoutAtCall);

/// <summary>
/// Deterministic, scriptable <see cref="IConCalLlmGateway"/>. Results come from fixture-only lookup tables
/// (unknown credits decompose to themselves, unknown albums and titles yield no artists). A call can be made to
/// fail with an <see cref="LlmBatchException"/> whose inner exception carries <see cref="SentinelInner"/> and
/// <see cref="SentinelPrompt"/>, to omit chosen Ids, or to block until the stage token is cancelled.
/// </summary>
internal sealed class ScriptedLlmGateway : IConCalLlmGateway
{
    public const string SentinelInner = "SENTINEL-INNER";
    public const string SentinelPrompt = "SENTINEL-PROMPT";
    public const string FailureMessage = "Gemini returned HTTP 503 for this batch";
    public const int FailureStatus = 503;
    public const int FailureRetries = 2;

    private readonly ConcurrentQueue<GatewayCall> _calls = new();
    private readonly int[] _ordinals = new int[3];
    private readonly TaskCompletionSource<GatewayCall> _blocked = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Raw credit (as sent) to its decomposition; unknown credits decompose to <c>[raw]</c>, <c>[]</c>.</summary>
    public Dictionary<string, (string[] Primary, string[] Featured)> Credits { get; } = new(StringComparer.Ordinal);

    /// <summary>Raw album (as sent) to its curators; unknown albums have none.</summary>
    public Dictionary<string, string[]> AlbumCurators { get; } = new(StringComparer.Ordinal);

    /// <summary>Title (as sent) to its featured artists and remixers; unknown titles have none.</summary>
    public Dictionary<string, (string[] Featured, string[] Remixers)> Titles { get; } = new(StringComparer.Ordinal);

    /// <summary>When true for a call, it throws a transient <see cref="LlmBatchException"/>.</summary>
    public Func<GatewayCall, bool> FailWhen { get; set; } = _ => false;

    /// <summary>When true for a call, it blocks until its cancellation token is cancelled.</summary>
    public Func<GatewayCall, bool> BlockWhen { get; set; } = _ => false;

    /// <summary>When true for an input, its Id is omitted from the result.</summary>
    public Func<GatewayOperation, string, bool> OmitWhen { get; set; } = (_, _) => false;

    /// <summary>Supplies <see cref="GatewayCall.StdoutAtCall"/>.</summary>
    public Func<string> StdoutSnapshot { get; set; } = () => string.Empty;

    /// <summary>Completes with the first call that blocked.</summary>
    public Task<GatewayCall> Blocked => _blocked.Task;

    public IReadOnlyList<GatewayCall> Calls => [.. _calls];

    public IReadOnlyList<GatewayCall> CallsFor(GatewayOperation operation) =>
        [.. _calls.Where(call => call.Operation == operation)];

    /// <summary>Every input sent to <paramref name="operation"/>, across all its calls, in call order.</summary>
    public IReadOnlyList<string> InputsFor(GatewayOperation operation) =>
        [.. CallsFor(operation).SelectMany(call => call.Inputs)];

    public async Task<LlmBatchResult<CreditBatchResultItem>> DecomposeCreditsAsync(
        IReadOnlyList<CreditBatchItem> batch, CancellationToken cancellationToken = default)
    {
        await BeginAsync(GatewayOperation.Credits, [.. batch.Select(item => item.RawCredit)], [], cancellationToken);
        return new LlmBatchResult<CreditBatchResultItem>(
            [.. batch
                .Where(item => !OmitWhen(GatewayOperation.Credits, item.RawCredit))
                .Select(item => Credits.TryGetValue(item.RawCredit, out var credit)
                    ? new CreditBatchResultItem(item.Id, credit.Primary, credit.Featured)
                    : new CreditBatchResultItem(item.Id, [item.RawCredit], []))],
            RetryCount: 0);
    }

    public async Task<LlmBatchResult<AlbumBatchResultItem>> ExtractAlbumCuratorsAsync(
        IReadOnlyList<AlbumBatchItem> batch, CancellationToken cancellationToken = default)
    {
        await BeginAsync(GatewayOperation.Albums, [.. batch.Select(item => item.RawAlbum)], [], cancellationToken);
        return new LlmBatchResult<AlbumBatchResultItem>(
            [.. batch
                .Where(item => !OmitWhen(GatewayOperation.Albums, item.RawAlbum))
                .Select(item => new AlbumBatchResultItem(item.Id, AlbumCurators.GetValueOrDefault(item.RawAlbum, [])))],
            RetryCount: 0);
    }

    public async Task<LlmBatchResult<TitleBatchResultItem>> ExtractTitleArtistsAsync(
        IReadOnlyList<TitleBatchItem> batch, CancellationToken cancellationToken = default)
    {
        await BeginAsync(
            GatewayOperation.Titles,
            [.. batch.Select(item => item.Title)],
            [.. batch.Select(item => item.MainArtists)],
            cancellationToken);
        return new LlmBatchResult<TitleBatchResultItem>(
            [.. batch
                .Where(item => !OmitWhen(GatewayOperation.Titles, item.Title))
                .Select(item => Titles.TryGetValue(item.Title, out var title)
                    ? new TitleBatchResultItem(item.Id, title.Featured, title.Remixers)
                    : new TitleBatchResultItem(item.Id, [], []))],
            RetryCount: 0);
    }

    private async Task BeginAsync(
        GatewayOperation operation,
        IReadOnlyList<string> inputs,
        IReadOnlyList<IReadOnlyList<string>> mainArtists,
        CancellationToken cancellationToken)
    {
        var call = new GatewayCall(
            operation, Interlocked.Increment(ref _ordinals[(int)operation]), inputs, mainArtists, StdoutSnapshot());
        _calls.Enqueue(call);

        if (BlockWhen(call))
        {
            // Continuations run asynchronously so Trigger() returns before the pipeline resumes.
            var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using (cancellationToken.Register(() => released.TrySetCanceled(cancellationToken)))
            {
                _blocked.TrySetResult(call);
                await released.Task;
            }
        }

        if (FailWhen(call))
        {
            throw new LlmBatchException(
                FailureMessage,
                isTransient: true,
                retryCount: FailureRetries,
                httpStatusCode: FailureStatus,
                innerException: new HttpRequestException(
                    $"{SentinelInner}: request body was {SentinelPrompt} {string.Join(" | ", inputs)}"));
        }
    }
}
