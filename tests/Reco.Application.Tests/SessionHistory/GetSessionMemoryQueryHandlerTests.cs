// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #48, Epic #3 FR-2.2):
//   GetSessionMemoryQuery : IQuery<MemoryWindow>
//   GetSessionMemoryQueryHandler(ISessionHistoryRepository, IPromptSetRepository,
//                                IAppSettingsRepository, IAppSettingsReader)
//     - active prompt set (blank -> "Default") with UseSession == false -> MemoryWindow(0, 0)
//     - otherwise (UseSession true, or set missing) -> MemoryWindow(session.ActiveBlockIds.Count,
//       SESSION_MEMORY_SIZE) where the size defaults to 25 (unparsable -> reader fallback 25)
//       and a negative size is clamped to 0.
// -----------------------------------------------------------------------------
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Queries;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.SessionHistory.SessionHistoryTestData;

namespace Reco.Application.Tests.SessionHistory;

public class GetSessionMemoryQueryHandlerTests
{
    private static readonly SettingKey MemorySizeKey = SettingKey.Create(AppSettingKeys.SessionMemorySize);

    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IPromptSetRepository _promptSets = Substitute.For<IPromptSetRepository>();
    private readonly IAppSettingsRepository _settingsRepository = Substitute.For<IAppSettingsRepository>();
    private readonly IAppSettingsReader _settings = Substitute.For<IAppSettingsReader>();

    public GetSessionMemoryQueryHandlerTests()
    {
        _settingsRepository.GivenActiveName("Jazz");
        _promptSets.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns(Set("Jazz", useSession: true));
        _repository.GetSessionAsync("Jazz", Arg.Any<CancellationToken>())
            .Returns(ListeningSession.Restore("Jazz", 7, [3, 5, 7]));
        _settings.GetIntAsync(MemorySizeKey, 25, Arg.Any<CancellationToken>()).Returns(25);
    }

    private GetSessionMemoryQueryHandler CreateHandler() => new(_repository, _promptSets, _settingsRepository, _settings);

    [Fact]
    public async Task Handle_UseSessionTrue_ReturnsActiveBlockCountAgainstMemorySize()
    {
        using var cts = new CancellationTokenSource();
        _settings.GetIntAsync(MemorySizeKey, 25, cts.Token).Returns(10);

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), cts.Token);

        result.Should().Be(MemoryWindow.Create(3, 10));
        await _promptSets.Received(1).GetByNameAsync(PromptSetName.Create("Jazz"), cts.Token);
        await _repository.Received(1).GetSessionAsync("Jazz", cts.Token);
    }

    [Fact]
    public async Task Handle_UseSessionFalse_ReturnsEmptyWindowWithoutReadingSession()
    {
        _promptSets.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns(Set("Jazz", useSession: false));

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), CancellationToken.None);

        result.Should().Be(MemoryWindow.Create(0, 0));
        await _repository.DidNotReceiveWithAnyArgs().GetSessionAsync(default!, default);
        await _settings.DidNotReceiveWithAnyArgs().GetIntAsync(default!, default, default);
    }

    [Fact]
    public async Task Handle_PromptSetMissing_ReturnsSessionWindow()
    {
        _promptSets.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns((PromptSet?)null);

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), CancellationToken.None);

        result.Should().Be(MemoryWindow.Create(3, 25));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Handle_ActivePromptSetAbsentOrBlank_UsesDefault(string? active)
    {
        _settingsRepository.GivenActiveName(active);
        _repository.GetSessionAsync("Default", Arg.Any<CancellationToken>()).Returns(ListeningSession.Create("Default"));

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), CancellationToken.None);

        result.Should().Be(MemoryWindow.Create(0, 25));
        await _promptSets.Received(1).GetByNameAsync(PromptSetName.Default, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task Handle_NegativeMemorySize_IsClampedToZero(int configured)
    {
        _settings.GetIntAsync(MemorySizeKey, 25, Arg.Any<CancellationToken>()).Returns(configured);

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), CancellationToken.None);

        result.Should().Be(MemoryWindow.Create(3, 0));
    }

    [Fact]
    public async Task Handle_InvalidMemorySize_UsesReaderFallbackOf25()
    {
        // An unparsable stored value makes the reader return the fallback the handler passes (25).
        _settings.GetIntAsync(MemorySizeKey, Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<int>(1));

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), CancellationToken.None);

        result.Should().Be(MemoryWindow.Create(3, 25));
    }

    [Fact]
    public async Task Handle_UsedAboveCapacity_IsReportedAsIs()
    {
        _settings.GetIntAsync(MemorySizeKey, 25, Arg.Any<CancellationToken>()).Returns(2);

        var result = await CreateHandler().Handle(new GetSessionMemoryQuery(), CancellationToken.None);

        result.Used.Should().Be(3);
        result.Capacity.Should().Be(2);
        result.RequiresEviction.Should().BeTrue();
    }
}
