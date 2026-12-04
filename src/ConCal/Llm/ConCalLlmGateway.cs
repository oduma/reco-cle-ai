using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm.Parsing;
using ConCal.Llm.Prompts;
using ConCal.Llm.Resilience;
using ConCal.Llm.Transport;
using Google.GenAI.Types;
using Microsoft.Extensions.Options;

namespace ConCal.Llm;

/// <summary>
/// <see cref="IConCalLlmGateway"/> over the Google Gemini API (Epic #96).
/// </summary>
/// <remarks>
/// <para>
/// Security advisory (Epic #94): song credit, album, and title metadata strings are sent to the Google Gemini API.
/// Credentials are read only through <see cref="IGeminiApiKeyGuard"/> (lazily, by the transport) and sent in the
/// <c>x-goog-api-key</c> header, never in the query string. Nothing here logs prompts, headers, or bodies.
/// </para>
/// <para>
/// Each call validates its batch, short-circuits empty batches without any I/O, builds the payload and config once,
/// and runs transport + parsing inside the resilient executor so malformed responses are retried.
/// </para>
/// </remarks>
internal sealed class ConCalLlmGateway(
    IOptions<ConCalOptions> options, IGeminiContentTransport transport, LlmResilientExecutor executor)
    : IConCalLlmGateway
{
    private readonly string _model = options.Value.Llm.Model;

    /// <inheritdoc />
    public Task<LlmBatchResult<CreditBatchResultItem>> DecomposeCreditsAsync(
        IReadOnlyList<CreditBatchItem> batch, CancellationToken cancellationToken = default)
    {
        LlmBatchInputValidator.ValidateCredits(batch);
        return RunAsync(
            LlmOperation.DecomposeCredits, batch, LlmRequestPayloads.Credits, static i => i.Id,
            LlmResponseParser.ParseCredits, cancellationToken);
    }

    /// <inheritdoc />
    public Task<LlmBatchResult<AlbumBatchResultItem>> ExtractAlbumCuratorsAsync(
        IReadOnlyList<AlbumBatchItem> batch, CancellationToken cancellationToken = default)
    {
        LlmBatchInputValidator.ValidateAlbums(batch);
        return RunAsync(
            LlmOperation.ExtractAlbumCurators, batch, LlmRequestPayloads.Albums, static i => i.Id,
            LlmResponseParser.ParseAlbums, cancellationToken);
    }

    /// <inheritdoc />
    public Task<LlmBatchResult<TitleBatchResultItem>> ExtractTitleArtistsAsync(
        IReadOnlyList<TitleBatchItem> batch, CancellationToken cancellationToken = default)
    {
        LlmBatchInputValidator.ValidateTitles(batch);
        return RunAsync(
            LlmOperation.ExtractTitleArtists, batch, LlmRequestPayloads.Tracks, static i => i.Id,
            LlmResponseParser.ParseTitles, cancellationToken);
    }

    private Task<LlmBatchResult<TResult>> RunAsync<TItem, TResult>(
        LlmOperation operation,
        IReadOnlyList<TItem> batch,
        Func<IReadOnlyList<TItem>, string> buildPayload,
        Func<TItem, int> idOf,
        Func<string?, IReadOnlyCollection<int>, IReadOnlyList<TResult>> parse,
        CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return Task.FromResult(new LlmBatchResult<TResult>([], 0));
        }

        var payload = buildPayload(batch);
        var config = GenerateContentConfigFactory.Create(operation.SystemPrompt, operation.Schema);
        int[] ids = [.. batch.Select(idOf)];

        return ExecuteAsync(operation.Name, payload, config, ids, parse, cancellationToken);
    }

    private async Task<LlmBatchResult<TResult>> ExecuteAsync<TResult>(
        string operationName,
        string payload,
        GenerateContentConfig config,
        int[] ids,
        Func<string?, IReadOnlyCollection<int>, IReadOnlyList<TResult>> parse,
        CancellationToken cancellationToken)
    {
        var (items, retryCount) = await executor.ExecuteAsync(
            operationName,
            async ct => parse(await transport.GenerateAsync(_model, payload, config, ct).ConfigureAwait(false), ids),
            cancellationToken).ConfigureAwait(false);

        return new LlmBatchResult<TResult>(items, retryCount);
    }
}
