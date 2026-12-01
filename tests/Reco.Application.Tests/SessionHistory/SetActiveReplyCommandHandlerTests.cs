// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #48, Epic #3 FR-2.2):
//   SetActiveReplyCommand(int ReplyId) : ICommand<bool>
//   SetActiveReplyCommandHandler(ISessionHistoryRepository, IAppSettingsRepository, IUnitOfWork,
//                                IDomainEventDispatcher, IDateTimeProvider)
//     - ReplyId <= 0 -> false (no I/O)
//     - ReplyId not in the active session's ActiveBlockIds -> false (nothing saved)
//     - otherwise session.SetActiveReply(id, now); SaveActiveReplyAsync; SaveChangesAsync;
//       dispatch ActiveReplyChangedEvent; clear events; true.
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Commands;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.SessionHistory;
using Reco.Domain.SessionHistory.Events;
using static Reco.Application.Tests.SessionHistory.SessionHistoryTestData;

namespace Reco.Application.Tests.SessionHistory;

public class SetActiveReplyCommandHandlerTests
{
    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly ListeningSession _session = ListeningSession.Restore("Jazz", 7, [3, 5, 7]);

    public SetActiveReplyCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _settings.GivenActiveName("Jazz");
        _repository.GetSessionAsync("Jazz", Arg.Any<CancellationToken>()).Returns(_session);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private SetActiveReplyCommandHandler CreateHandler() => new(_repository, _settings, _unitOfWork, _dispatcher, _clock);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Handle_NonPositiveReplyId_ReturnsFalseWithoutIo(int replyId)
    {
        var result = await CreateHandler().Handle(new SetActiveReplyCommand(replyId), CancellationToken.None);

        result.Should().BeFalse();
        await _settings.DidNotReceiveWithAnyArgs().GetAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs().GetSessionAsync(default!, default);
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task Handle_ReplyNotActive_ReturnsFalseWithoutSaving()
    {
        var result = await CreateHandler().Handle(new SetActiveReplyCommand(4), CancellationToken.None);

        result.Should().BeFalse();
        _session.ActiveReplyId.Should().Be(7);
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task Handle_ActiveReply_SetsSavesCommitsAndDispatchesInOrder()
    {
        using var cts = new CancellationTokenSource();

        var result = await CreateHandler().Handle(new SetActiveReplyCommand(3), cts.Token);

        result.Should().BeTrue();
        _session.ActiveReplyId.Should().Be(3);
        Received.InOrder(() =>
        {
            _repository.GetSessionAsync("Jazz", cts.Token);
            _repository.SaveActiveReplyAsync(_session, cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        _dispatched.Should().ContainSingle().Which.Should().Be(new ActiveReplyChangedEvent("Jazz", 7, 3, Now));
        _session.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ReplyAlreadyActive_ReturnsTrueAndDispatchesNoEvent()
    {
        var result = await CreateHandler().Handle(new SetActiveReplyCommand(7), CancellationToken.None);

        result.Should().BeTrue();
        await _repository.Received(1).SaveActiveReplyAsync(_session, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _dispatched.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Handle_ActivePromptSetAbsentOrBlank_UsesDefaultSession(string? active)
    {
        _settings.GivenActiveName(active);
        var defaultSession = ListeningSession.Restore("Default", null, [11]);
        _repository.GetSessionAsync("Default", Arg.Any<CancellationToken>()).Returns(defaultSession);

        var result = await CreateHandler().Handle(new SetActiveReplyCommand(11), CancellationToken.None);

        result.Should().BeTrue();
        defaultSession.ActiveReplyId.Should().Be(11);
        _dispatched.Should().ContainSingle().Which.Should().Be(new ActiveReplyChangedEvent("Default", null, 11, Now));
    }

    private async Task AssertNothingSavedAsync()
    {
        await _repository.DidNotReceiveWithAnyArgs().SaveActiveReplyAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await _dispatcher.DidNotReceiveWithAnyArgs().DispatchAsync(default!, default);
    }
}
