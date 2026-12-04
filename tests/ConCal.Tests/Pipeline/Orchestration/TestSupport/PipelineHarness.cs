using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Observability;
using ConCal.Pipeline;
using ConCal.Pipeline.Pass2;
using ConCal.Pipeline.Stages;
using ConCal.Tests.Llm.TestSupport;
using ConCal.Tests.Observability.TestSupport;

namespace ConCal.Tests.Pipeline.Orchestration.TestSupport;

/// <summary>
/// Wires a real <see cref="ConCalPipeline"/> (real stages, real <see cref="RunReportWriter"/>) to NSubstitute ports.
/// The substituted store behaves like a tiny in-memory database: sync registers filenames as pending, commits mark them
/// processed, cache reads return only the requested keys that were seeded or upserted, and the summary is computed
/// from that state. The gateway echoes every batch by default. Batch size 2, concurrency 1, breaker threshold 5.
/// </summary>
internal sealed class PipelineHarness : IDisposable
{
    public const string ClementinePath = "/music/clementine.db";
    public const string OutputPath = "/music/music_connections.db";

    private readonly Lock _gate = new();
    private readonly HashSet<string> _known = new(StringComparer.Ordinal);
    private readonly HashSet<string> _processed = new(StringComparer.Ordinal);
    private int _connections;

    public PipelineHarness()
    {
        Options.Database.ClementineDbPath = ClementinePath;
        Options.Database.OutputDbPath = OutputPath;
        Options.Llm.Model = "test-model";
        Options.Llm.CreditBatchSize = 2;
        Options.Llm.AlbumBatchSize = 2;
        Options.Llm.TrackBatchSize = 2;
        Options.Llm.MaxConcurrency = 1;
        Options.Llm.MaxConsecutiveBatchFailures = 5;

        Reader.ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(_ => Task.FromResult<IReadOnlyList<ClementineSong>>(Library));
        ConfigureStore();

        Gateway.DecomposeCreditsAsync(default!, default)
            .ReturnsForAnyArgs(ci => EchoCredits(ci.ArgAt<IReadOnlyList<CreditBatchItem>>(0)));
        Gateway.ExtractAlbumCuratorsAsync(default!, default)
            .ReturnsForAnyArgs(ci => EchoAlbums(ci.ArgAt<IReadOnlyList<AlbumBatchItem>>(0)));
        Gateway.ExtractTitleArtistsAsync(default!, default)
            .ReturnsForAnyArgs(ci => EchoTitles(ci.ArgAt<IReadOnlyList<TitleBatchItem>>(0)));
    }

    public ConCalOptions Options { get; } = new();

    public List<ClementineSong> Library { get; } = [];

    /// <summary>Pre-existing pending filenames (e.g. orphans whose song left the library).</summary>
    public HashSet<string> PreExistingPending { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, CreditDecomposition> StoredCredits { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, AlbumCuratorResult> StoredAlbums { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> ArtistFrequencies { get; } = new(StringComparer.Ordinal) { ["Artist"] = 1 };

    public List<string> LoadedConfigFiles { get; } = ["appsettings.json"];

    public IClementineLibraryReader Reader { get; } = Substitute.For<IClementineLibraryReader>();

    public IConnectionsStore Store { get; } = Substitute.For<IConnectionsStore>();

    public IConCalLlmGateway Gateway { get; } = Substitute.For<IConCalLlmGateway>();

    public RecordingReporter Reporter { get; } = new();

    public ManualTimeProvider Clock { get; } = new();

    public CancellationTokenSource Shutdown { get; } = new();

    public IReadOnlyList<string> Messages => Reporter.Messages;

    public IReadOnlyList<string> MessagesAt(ConCalLogLevel level) =>
        [.. Reporter.Entries.Where(e => e.Level == level).Select(e => e.Message)];

    public int GatewayCallCount => Gateway.ReceivedCalls().Count();

    public static ClementineSong Song(string name, string artist = "", string album = "", string title = "") =>
        new($"file:///music/{name}", title, artist, "", album, "");

    public ConCalPipeline Build()
    {
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        var writer = new RunReportWriter(Reporter, new ProgressFormatter(), Clock, reportEveryNBatches: 100);
        return new ConCalPipeline(
            Store,
            Reader,
            new CreditDecompositionStage(Gateway, Store, options, writer),
            new AlbumCuratorStage(Gateway, Store, options, writer),
            new TrackAssemblyStage(Gateway, Store, options, writer),
            new ArtistNormalizationPass(Store, options, Clock),
            writer,
            Reporter,
            options,
            new StartupContext(LoadedConfigFiles),
            Clock);
    }

    public Task<RunResult> RunAsync() => Build().RunAsync(Shutdown.Token);

    /// <summary>Marks filenames as already committed by an earlier run.</summary>
    public void SeedProcessed(IEnumerable<string> filenames)
    {
        lock (_gate)
        {
            foreach (var filename in filenames)
            {
                _known.Add(filename);
                _processed.Add(filename);
            }
        }
    }

    /// <summary>The last value printed for a labelled report line such as <c>"Outcome"</c>.</summary>
    public string ReportValue(string label) =>
        Messages.Last(m => m.TrimStart().StartsWith(label + " ", StringComparison.Ordinal) && m.Contains(" : ", StringComparison.Ordinal))
            .Split(" : ", 2)[1];

    public IReadOnlyList<IReadOnlyCollection<string>> SyncCalls() =>
        [.. Store.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IConnectionsStore.SyncProcessingStatusAsync))
            .Select(c => (IReadOnlyCollection<string>)c.GetArguments()[0]!)];

    public static Task<LlmBatchResult<CreditBatchResultItem>> EchoCredits(IReadOnlyList<CreditBatchItem> items) =>
        Task.FromResult(new LlmBatchResult<CreditBatchResultItem>(
            [.. items.Select(i => new CreditBatchResultItem(i.Id, [i.RawCredit], []))], 0));

    public static Task<LlmBatchResult<AlbumBatchResultItem>> EchoAlbums(IReadOnlyList<AlbumBatchItem> items) =>
        Task.FromResult(new LlmBatchResult<AlbumBatchResultItem>(
            [.. items.Select(i => new AlbumBatchResultItem(i.Id, []))], 0));

    public static Task<LlmBatchResult<TitleBatchResultItem>> EchoTitles(IReadOnlyList<TitleBatchItem> items) =>
        Task.FromResult(new LlmBatchResult<TitleBatchResultItem>(
            [.. items.Select(i => new TitleBatchResultItem(i.Id, [], []))], 0));

    public void Dispose() => Shutdown.Dispose();

    private void ConfigureStore()
    {
        Store.SyncProcessingStatusAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                lock (_gate)
                {
                    var files = ci.ArgAt<IReadOnlyCollection<string>>(0);
                    var added = files.Count(_known.Add);
                    return Task.FromResult(new SyncStatusResult(_known.Count, added, _processed.Count, _known.Count - _processed.Count));
                }
            });

        Store.GetPendingFilenamesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                lock (_gate)
                {
                    var pending = _known.Where(f => !_processed.Contains(f)).Concat(PreExistingPending).ToHashSet(StringComparer.Ordinal);
                    return Task.FromResult<IReadOnlySet<string>>(pending);
                }
            });

        Store.GetCachedCreditsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyDictionary<string, CreditDecomposition>>(
                ci.ArgAt<IReadOnlyCollection<string>>(0).Where(StoredCredits.ContainsKey).ToDictionary(k => k, k => StoredCredits[k])));

        Store.GetCachedAlbumsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyDictionary<string, AlbumCuratorResult>>(
                ci.ArgAt<IReadOnlyCollection<string>>(0).Where(StoredAlbums.ContainsKey).ToDictionary(k => k, k => StoredAlbums[k])));

        Store.CommitTrackBatchAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<IReadOnlyCollection<SongArtistConnection>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                lock (_gate)
                {
                    _processed.UnionWith(ci.ArgAt<IReadOnlyCollection<string>>(0));
                    _connections += ci.ArgAt<IReadOnlyCollection<SongArtistConnection>>(1).Count;
                }

                return Task.CompletedTask;
            });

        Store.GetArtistNameFrequenciesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult<IReadOnlyDictionary<string, int>>(ArtistFrequencies));

        Store.ApplyArtistRenamesAsync(Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<IReadOnlyDictionary<string, string>>(0).Count);

        Store.GetSummaryAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                lock (_gate)
                {
                    var total = _known.Count + PreExistingPending.Count;
                    return Task.FromResult(new ConnectionStoreSummary(
                        total, _processed.Count, total - _processed.Count, _connections, ArtistFrequencies.Count));
                }
            });
    }
}
