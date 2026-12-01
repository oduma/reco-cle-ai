// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #48, Epic #3 FR-2.2):
//   BustSessionMemoryCommand : ICommand
//   BustSessionMemoryCommandHandler(ISessionHistoryRepository, IAppSettingsRepository, IUnitOfWork,
//                                   IDomainEventDispatcher, IDateTimeProvider)
//     - active prompt set (blank -> "Default"); session.Bust(clock.UtcNow); DeactivateAllAsync;
//       SaveActiveReplyAsync(session); SaveChangesAsync; then dispatch SessionMemoryBustedEvent
//       and clear the aggregate's events.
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

public class BustSessionMemoryCommandHandlerTests
{
    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly ListeningSession _session = ListeningSession.Restore("Jazz", 7, [3, 5, 7]);

    public BustSessionMemoryCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _settings.GivenActiveName("Jazz");
        _repository.GetSessionAsync("Jazz", Arg.Any<CancellationToken>()).Returns(_session);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private BustSessionMemoryCommandHandler CreateHandler() => new(_repository, _settings, _unitOfWork, _dispatcher, _clock);

    [Fact]
    public async Task Handle_BustsSessionAndPersistsInOrder()
    {
        using var cts = new CancellationTokenSource();

        await CreateHandler().Handle(new BustSessionMemoryCommand(), cts.Token);

        Received.InOrder(() =>
        {
            _repository.GetSessionAsync("Jazz", cts.Token);
            _repository.DeactivateAllAsync("Jazz", cts.Token);
            _repository.SaveActiveReplyAsync(_session, cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        _session.ActiveReplyId.Should().BeNull();
        _session.ActiveBlockIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_DispatchesBustedEventAndClearsAggregateEvents()
    {
        await CreateHandler().Handle(new BustSessionMemoryCommand(), CancellationToken.None);

        _dispatched.Should().ContainSingle()
            .Which.Should().Be(new SessionMemoryBustedEvent("Jazz", Now));
        _session.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Handle_ActivePromptSetAbsentOrBlank_BustsDefault(string? active)
    {
        _settings.GivenActiveName(active);
        var defaultSession = ListeningSession.Create("Default");
        _repository.GetSessionAsync("Default", Arg.Any<CancellationToken>()).Returns(defaultSession);

        await CreateHandler().Handle(new BustSessionMemoryCommand(), CancellationToken.None);

        await _repository.Received(1).DeactivateAllAsync("Default", Arg.Any<CancellationToken>());
        await _repository.Received(1).SaveActiveReplyAsync(defaultSession, Arg.Any<CancellationToken>());
        _dispatched.Should().ContainSingle().Which.Should().Be(new SessionMemoryBustedEvent("Default", Now));
    }
}
