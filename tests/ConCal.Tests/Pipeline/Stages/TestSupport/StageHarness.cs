using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Observability;
using ConCal.Pipeline.Execution;
using ConCal.Pipeline.Stages;

namespace ConCal.Tests.Pipeline.Stages.TestSupport;

/// <summary>
/// Wires a stage under test to NSubstitute ports, a <see cref="StringWriter"/>-backed <see cref="ConsoleReporter"/>
/// (so tests can inspect exactly what reaches stdout and stderr) and a fresh <see cref="PipelineRunState"/>.
/// Defaults: batch size 2 for every stage, concurrency 1, breaker threshold 5, progress every 100 batches.
/// </summary>
internal sealed class StageHarness : IDisposable
{
    public StageHarness(Action<LlmOptions>? configureLlm = null, int reportEveryNBatches = 100)
    {
        Options.Llm.CreditBatchSize = 2;
        Options.Llm.AlbumBatchSize = 2;
        Options.Llm.TrackBatchSize = 2;
        Options.Llm.MaxConcurrency = 1;
        Options.Llm.MaxConsecutiveBatchFailures = 5;
        configureLlm?.Invoke(Options.Llm);

        Writer = new RunReportWriter(
            new ConsoleReporter(Stdout, Stderr, ConCalLogLevel.Trace),
            new ProgressFormatter(),
            TimeProvider.System,
            reportEveryNBatches);
        State = new PipelineRunState(Shutdown.Token, Options.Llm.MaxConsecutiveBatchFailures);
    }

    public ConCalOptions Options { get; } = new();

    public IConCalLlmGateway Gateway { get; } = Substitute.For<IConCalLlmGateway>();

    public IConnectionsStore Store { get; } = Substitute.For<IConnectionsStore>();

    public StringWriter Stdout { get; } = new();

    public StringWriter Stderr { get; } = new();

    public RunReportWriter Writer { get; }

    public CancellationTokenSource Shutdown { get; } = new();

    public PipelineRunState State { get; }

    public string AllOutput => Stdout.ToString() + Stderr.ToString();

    public IReadOnlyList<string> StdoutLines => SplitLines(Stdout.ToString());

    public IReadOnlyList<string> StderrLines => SplitLines(Stderr.ToString());

    public CreditDecompositionStage CreditStage() => new(Gateway, Store, Microsoft.Extensions.Options.Options.Create(Options), Writer);

    public AlbumCuratorStage AlbumStage() => new(Gateway, Store, Microsoft.Extensions.Options.Options.Create(Options), Writer);

    public TrackAssemblyStage TrackStage() => new(Gateway, Store, Microsoft.Extensions.Options.Options.Create(Options), Writer);

    public void OnCredits(Func<IReadOnlyList<CreditBatchItem>, CancellationToken, Task<LlmBatchResult<CreditBatchResultItem>>> handler) =>
        Gateway.DecomposeCreditsAsync(default!, default)
            .ReturnsForAnyArgs(ci => handler(ci.ArgAt<IReadOnlyList<CreditBatchItem>>(0), ci.ArgAt<CancellationToken>(1)));

    public void OnAlbums(Func<IReadOnlyList<AlbumBatchItem>, CancellationToken, Task<LlmBatchResult<AlbumBatchResultItem>>> handler) =>
        Gateway.ExtractAlbumCuratorsAsync(default!, default)
            .ReturnsForAnyArgs(ci => handler(ci.ArgAt<IReadOnlyList<AlbumBatchItem>>(0), ci.ArgAt<CancellationToken>(1)));

    public void OnTitles(Func<IReadOnlyList<TitleBatchItem>, CancellationToken, Task<LlmBatchResult<TitleBatchResultItem>>> handler) =>
        Gateway.ExtractTitleArtistsAsync(default!, default)
            .ReturnsForAnyArgs(ci => handler(ci.ArgAt<IReadOnlyList<TitleBatchItem>>(0), ci.ArgAt<CancellationToken>(1)));

    /// <summary>Resolves every credit as primary <c>P:{raw}</c>, featured <c>F:{raw}</c>.</summary>
    public static Task<LlmBatchResult<CreditBatchResultItem>> EchoCredits(IReadOnlyList<CreditBatchItem> items, int retryCount = 0) =>
        Task.FromResult(new LlmBatchResult<CreditBatchResultItem>(
            [.. items.Select(i => new CreditBatchResultItem(i.Id, ["P:" + i.RawCredit], ["F:" + i.RawCredit]))], retryCount));

    /// <summary>Resolves every album with curator <c>C:{raw}</c>.</summary>
    public static Task<LlmBatchResult<AlbumBatchResultItem>> EchoAlbums(IReadOnlyList<AlbumBatchItem> items, int retryCount = 0) =>
        Task.FromResult(new LlmBatchResult<AlbumBatchResultItem>(
            [.. items.Select(i => new AlbumBatchResultItem(i.Id, ["C:" + i.RawAlbum]))], retryCount));

    /// <summary>Resolves every title with featured <c>Feat:{title}</c> and remixer <c>Rmx:{title}</c>.</summary>
    public static Task<LlmBatchResult<TitleBatchResultItem>> EchoTitles(IReadOnlyList<TitleBatchItem> items, int retryCount = 0) =>
        Task.FromResult(new LlmBatchResult<TitleBatchResultItem>(
            [.. items.Select(i => new TitleBatchResultItem(i.Id, ["Feat:" + i.Title], ["Rmx:" + i.Title]))], retryCount));

    public IReadOnlyList<IReadOnlyList<T>> GatewayBatches<T>(string methodName) =>
        [.. Gateway.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == methodName)
            .Select(c => (IReadOnlyList<T>)c.GetArguments()[0]!)];

    public void Dispose()
    {
        State.Dispose();
        Shutdown.Dispose();
        Stdout.Dispose();
        Stderr.Dispose();
    }

    private static string[] SplitLines(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
