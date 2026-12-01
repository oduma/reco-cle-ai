// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #39, Epic #2 FR-2.8):
//   DeletePromptSetCommand(int Id) : ICommand
//   DeletePromptSetCommandHandler(IPromptSetRepository, IAppSettingsRepository, IUnitOfWork,
//                                 IDomainEventDispatcher, IDateTimeProvider)
//     - missing id -> PromptSetNotFoundException, nothing deleted.
//     - DeleteAsync, then one SaveChangesAsync after all mutations.
//     - deleted set not active -> pointer untouched, no events dispatched.
//     - deleted set active (case-insensitive; absent pointer means "Default"):
//         * remaining sets (excluding the deleted id, ordered by name ignoring case) -> pointer = first.
//         * none remain -> AddAsync a new "Default" (useSession true, empty template) and point at it.
//       The pointer's SettingUpdatedEvent is dispatched once after the save, then cleared.
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;
using static Reco.Application.Tests.SettingsAndPrompts.PromptSets.PromptSetTestData;

namespace Reco.Application.Tests.SettingsAndPrompts.PromptSets;

public class DeletePromptSetCommandHandlerTests
{
    private const int Id = 5;

    private readonly IPromptSetRepository _promptSets = Substitute.For<IPromptSetRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly List<AppSetting> _upserted = [];
    private readonly List<PromptSet> _added = [];
    private readonly PromptSet _existing = Set(Id, "jazz");

    public DeletePromptSetCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _promptSets.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns(_existing);
        _promptSets.AddAsync(Arg.Do<PromptSet>(_added.Add), Arg.Any<CancellationToken>()).Returns(1);
        _settings.UpsertAsync(Arg.Do<AppSetting>(_upserted.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private DeletePromptSetCommandHandler CreateHandler() => new(_promptSets, _settings, _unitOfWork, _dispatcher, _clock);

    [Fact]
    public async Task Handle_WhenMissing_ThrowsNotFoundAndDeletesNothing()
    {
        _promptSets.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns((PromptSet?)null);

        var act = () => CreateHandler().Handle(new DeletePromptSetCommand(Id), CancellationToken.None);

        (await act.Should().ThrowAsync<PromptSetNotFoundException>()).Which.Message.Should().Contain("5");
        await _promptSets.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
        _settings.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_NonActiveSet_DeletesAndSavesWithoutTouchingPointerOrDispatching()
    {
        using var cts = new CancellationTokenSource();
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns(ActivePointer("Other"));

        await CreateHandler().Handle(new DeletePromptSetCommand(Id), cts.Token);

        await _promptSets.Received(1).DeleteAsync(Id, cts.Token);
        await _promptSets.DidNotReceiveWithAnyArgs().GetAllAsync(default);
        await _settings.DidNotReceiveWithAnyArgs().UpsertAsync(default!, default);
        await _unitOfWork.Received(1).SaveChangesAsync(cts.Token);
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ActiveSetWithRemaining_PointsAtFirstRemainingByNameIgnoringDeletedRow()
    {
        using var cts = new CancellationTokenSource();
        var pointer = ActivePointer("JAZZ");
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns(pointer);
        // The deleted row may still be returned before the save is flushed; it must be skipped.
        _promptSets.GetAllAsync(Arg.Any<CancellationToken>()).Returns([Set(8, "zebra"), _existing, Set(3, "blues"), Set(4, "Ambient")]);

        await CreateHandler().Handle(new DeletePromptSetCommand(Id), cts.Token);

        await _promptSets.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _settings.Received(1).UpsertAsync(pointer, cts.Token);
        pointer.Value.Should().Be("Ambient");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _dispatcher.Received(1).DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        Received.InOrder(() =>
        {
            _promptSets.DeleteAsync(Id, cts.Token);
            _settings.UpsertAsync(pointer, cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        _dispatched.Should().Equal(new SettingUpdatedEvent(ActiveKey, "Ambient", Now));
        pointer.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_LastSetWhileActiveViaAbsentPointer_RecreatesDefaultAndActivatesIt()
    {
        using var cts = new CancellationTokenSource();
        var defaultSet = Set(Id, "default");
        _promptSets.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns(defaultSet);
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns((AppSetting?)null);
        _promptSets.GetAllAsync(Arg.Any<CancellationToken>()).Returns([defaultSet]);

        await CreateHandler().Handle(new DeletePromptSetCommand(Id), cts.Token);

        var recreated = _added.Should().ContainSingle().Subject;
        recreated.Id.Should().Be(0);
        recreated.Name.Value.Should().Be("Default");
        recreated.UseSession.Should().BeTrue();
        recreated.Template.Text.Should().BeEmpty();
        recreated.CreatedAt.Should().Be(Now);

        var pointer = _upserted.Should().ContainSingle().Subject;
        pointer.Key.Should().Be(ActiveKey);
        pointer.Value.Should().Be("Default");
        Received.InOrder(() =>
        {
            _promptSets.DeleteAsync(Id, cts.Token);
            _promptSets.AddAsync(recreated, cts.Token);
            _settings.UpsertAsync(pointer, cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _dispatched.Should().Equal(new SettingUpdatedEvent(ActiveKey, "Default", Now));
        pointer.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_LastSetWhenRepositoryAlreadyEmpty_RecreatesDefault()
    {
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns(ActivePointer("jazz"));
        _promptSets.GetAllAsync(Arg.Any<CancellationToken>()).Returns([]);

        await CreateHandler().Handle(new DeletePromptSetCommand(Id), CancellationToken.None);

        _added.Should().ContainSingle().Which.Name.Should().Be(PromptSetName.Default);
        _upserted.Should().ContainSingle().Which.Value.Should().Be("Default");
    }
}
