// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #48, Epic #3 FR-2.2):
//   GetSessionHistoryQuery : IQuery<SessionHistorySnapshot>
//   GetSessionHistoryQueryHandler(ISessionHistoryRepository, IAppSettingsRepository)
//     - returns GetSnapshotAsync(active prompt set name, blank -> "Default") unchanged.
// -----------------------------------------------------------------------------
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SessionHistory.Queries;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SessionHistory;
using static Reco.Application.Tests.SessionHistory.SessionHistoryTestData;

namespace Reco.Application.Tests.SessionHistory;

public class GetSessionHistoryQueryHandlerTests
{
    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();

    private GetSessionHistoryQueryHandler CreateHandler() => new(_repository, _settings);

    [Fact]
    public async Task Handle_ReturnsSnapshotOfActivePromptSet()
    {
        using var cts = new CancellationTokenSource();
        _settings.GivenActiveName("Jazz");
        var snapshot = new SessionHistorySnapshot(
            [SessionHistoryTurn.Create(4, SessionEventType.AiReply, "Try these", Earlier, hasSuggestions: true, mood: null)],
            ActiveReplyId: 4);
        _repository.GetSnapshotAsync("Jazz", cts.Token).Returns(snapshot);

        var result = await CreateHandler().Handle(new GetSessionHistoryQuery(), cts.Token);

        result.Should().BeSameAs(snapshot);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Handle_ActivePromptSetAbsentOrBlank_ReadsDefault(string? active)
    {
        _settings.GivenActiveName(active);
        var snapshot = new SessionHistorySnapshot([], ActiveReplyId: null);
        _repository.GetSnapshotAsync("Default", Arg.Any<CancellationToken>()).Returns(snapshot);

        var result = await CreateHandler().Handle(new GetSessionHistoryQuery(), CancellationToken.None);

        result.Should().BeSameAs(snapshot);
    }
}
