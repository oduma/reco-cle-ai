using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Observability.Reports;
using ConCal.Pipeline.Pass2;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Pipeline.Pass2;

public sealed class ArtistNormalizationPassTests
{
    private readonly IConnectionsStore _store = Substitute.For<IConnectionsStore>();
    private readonly ManualTimeProvider _clock = new();
    private readonly ConCalOptions _options = new();

    private ArtistNormalizationPass Pass() =>
        new(_store, Microsoft.Extensions.Options.Options.Create(_options), _clock);

    private void Frequencies(Dictionary<string, int> frequencies, TimeSpan? readTakes = null) =>
        _store.GetArtistNameFrequenciesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                _clock.Advance(readTakes ?? TimeSpan.Zero);
                return Task.FromResult<IReadOnlyDictionary<string, int>>(frequencies);
            });

    [Fact]
    public async Task RunAsync_MapsNormalizerResult_UpdatedRowsFromStore_ElapsedFromTimeProvider()
    {
        Dictionary<string, int> frequencies = new(StringComparer.Ordinal)
        {
            ["Beatles"] = 5,
            ["beatles"] = 1,
            ["The Who"] = 3,
            ["Björk"] = 2,
            ["Bjork"] = 1,
        };
        var expected = ArtistNameNormalizer.Normalize(frequencies, _options.Normalization);
        Frequencies(frequencies, TimeSpan.FromSeconds(42));
        _store.ApplyArtistRenamesAsync(Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>())
            .Returns(7);

        var summary = await Pass().RunAsync(CancellationToken.None);

        summary.Should().Be(new Pass2Summary(
            expected.DistinctBefore,
            expected.MergedVariants,
            expected.RenamedVariants,
            expected.DistinctAfter,
            UpdatedRows: 7,
            Elapsed: TimeSpan.FromSeconds(42)));
        expected.RenamedVariants.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task RunAsync_ReadsWithShutdownToken_AppliesRenamesWithNone_PassingTheRenameMap()
    {
        using var shutdown = new CancellationTokenSource();
        Dictionary<string, int> frequencies = new(StringComparer.Ordinal) { ["Beatles"] = 5, ["beatles"] = 1 };
        Frequencies(frequencies);
        IReadOnlyDictionary<string, string>? appliedMap = null;
        CancellationToken appliedToken = shutdown.Token;
        _store.ApplyArtistRenamesAsync(Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                appliedMap = ci.ArgAt<IReadOnlyDictionary<string, string>>(0);
                appliedToken = ci.ArgAt<CancellationToken>(1);
                return 1;
            });

        await Pass().RunAsync(shutdown.Token);

        await _store.Received(1).GetArtistNameFrequenciesAsync(shutdown.Token);
        appliedToken.Should().Be(CancellationToken.None);
        appliedMap.Should().BeEquivalentTo(new Dictionary<string, string> { ["beatles"] = "Beatles" });
    }

    [Fact]
    public async Task RunAsync_HonoursStripLeadingTheOption()
    {
        _options.Normalization.StripLeadingTheForMatching = true;
        Frequencies(new Dictionary<string, int>(StringComparer.Ordinal) { ["The Who"] = 3, ["Who"] = 1 });

        var summary = await Pass().RunAsync(CancellationToken.None);

        summary.MergedVariants.Should().Be(1);
        summary.DistinctAfter.Should().Be(1);
    }

    [Fact]
    public async Task RunAsync_EmptyStore_StillAppliesEmptyMap_ReportsZeros()
    {
        Frequencies(new Dictionary<string, int>());

        var summary = await Pass().RunAsync(CancellationToken.None);

        await _store.Received(1).ApplyArtistRenamesAsync(
            Arg.Is<IReadOnlyDictionary<string, string>>(m => m.Count == 0), CancellationToken.None);
        summary.Should().Be(new Pass2Summary(0, 0, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task RunAsync_FrequencyReadCancelled_Propagates_AndAppliesNothing()
    {
        using var shutdown = new CancellationTokenSource();
        await shutdown.CancelAsync();
        _store.GetArtistNameFrequenciesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromCanceled<IReadOnlyDictionary<string, int>>(shutdown.Token));

        var act = () => Pass().RunAsync(shutdown.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
    }

    [Fact]
    public void Pass_HasNoLlmGatewayDependency()
    {
        typeof(ArtistNormalizationPass).GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Should().NotContain(p => p.ParameterType == typeof(IConCalLlmGateway));
    }
}
