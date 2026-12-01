// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #39, Epic #2 FR-2.7):
//   UpdatePromptSetCommand(int Id, string Name, bool UseSession, string? RecommendationPrompt) : ICommand<PromptSet>
//   UpdatePromptSetCommandHandler(IPromptSetRepository, IAppSettingsRepository, IUnitOfWork,
//                                 IDomainEventDispatcher, IDateTimeProvider)
//     - name/template validated first (blank name -> DomainException, no I/O).
//     - missing id -> PromptSetNotFoundException.
//     - name differs case-insensitively and is taken -> PromptSetConflictException (no writes).
//       A case-only rename of the same set skips the lookup and is allowed.
//     - existing.Update(...) + UpdateAsync.
//     - when the text of the name changed (any change, including letter case) and the active name
//       (ACTIVE_PROMPT_SET_NAME, default "Default") equals the previous name case-insensitively,
//       the pointer is upserted to the new name (AppSetting.Create/UpdateValue path).
//     - exactly one SaveChangesAsync, then one DispatchAsync with every raised event; events cleared.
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

public class UpdatePromptSetCommandHandlerTests
{
    private const int Id = 5;

    private readonly IPromptSetRepository _promptSets = Substitute.For<IPromptSetRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly List<AppSetting> _upserted = [];
    private readonly PromptSet _existing = Set(Id, "jazz", useSession: true, template: "old");

    public UpdatePromptSetCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _promptSets.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns(_existing);
        _promptSets.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns((PromptSet?)null);
        _settings.UpsertAsync(Arg.Do<AppSetting>(_upserted.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private UpdatePromptSetCommandHandler CreateHandler() => new(_promptSets, _settings, _unitOfWork, _dispatcher, _clock);

    private void GivenActivePointer(string value) =>
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns(ActivePointer(value));

    private static PromptSetUpdatedEvent UpdatedEvent(string previous, string name, bool useSession = true) =>
        new(Id, PromptSetName.Create(previous), PromptSetName.Create(name), useSession, Now);

    [Fact]
    public async Task Handle_WhenMissing_ThrowsNotFoundWithoutWrites()
    {
        _promptSets.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns((PromptSet?)null);

        var act = () => CreateHandler().Handle(new UpdatePromptSetCommand(Id, "Blues", true, "x"), CancellationToken.None);

        await act.Should().ThrowAsync<PromptSetNotFoundException>();
        await _promptSets.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        _settings.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WithBlankName_ThrowsDomainExceptionWithoutAnyIo(string? blankName)
    {
        var act = () => CreateHandler().Handle(new UpdatePromptSetCommand(Id, blankName!, true, "x"), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _promptSets.ReceivedCalls().Should().BeEmpty();
        _settings.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenNewNameTakenByAnotherSet_ThrowsConflictAndLeavesSetUntouched()
    {
        _promptSets.GetByNameAsync(Arg.Is<PromptSetName>(n => n.Value == "Rock"), Arg.Any<CancellationToken>())
            .Returns(Set(9, "rock"));

        var act = () => CreateHandler().Handle(new UpdatePromptSetCommand(Id, "Rock", false, "new"), CancellationToken.None);

        (await act.Should().ThrowAsync<PromptSetConflictException>()).Which.Message.Should().Contain("Rock");
        _existing.Name.Value.Should().Be("jazz");
        _existing.DomainEvents.Should().BeEmpty();
        await _promptSets.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithUnchangedName_UpdatesFieldsWithoutTouchingActivePointer()
    {
        using var cts = new CancellationTokenSource();
        GivenActivePointer("jazz");

        var result = await CreateHandler().Handle(new UpdatePromptSetCommand(Id, "jazz", false, "new"), cts.Token);

        result.Should().BeSameAs(_existing);
        result.UseSession.Should().BeFalse();
        result.Template.Text.Should().Be("new");
        result.UpdatedAt.Should().Be(Now);
        await _promptSets.DidNotReceiveWithAnyArgs().GetByNameAsync(default!, default);
        await _promptSets.Received(1).UpdateAsync(_existing, cts.Token);
        _settings.ReceivedCalls().Should().BeEmpty();
        await _unitOfWork.Received(1).SaveChangesAsync(cts.Token);
        _dispatched.Should().Equal(UpdatedEvent("jazz", "jazz", useSession: false));
        _existing.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithNullPrompt_StoresEmptyTemplate()
    {
        var result = await CreateHandler().Handle(new UpdatePromptSetCommand(Id, "jazz", true, null), CancellationToken.None);

        result.Template.Text.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_CaseOnlyRenameOfActiveSet_IsAllowedAndSyncsPointerCasing()
    {
        GivenActivePointer("jazz");

        var result = await CreateHandler().Handle(new UpdatePromptSetCommand(Id, "Jazz", true, "old"), CancellationToken.None);

        result.Name.Value.Should().Be("Jazz");
        await _promptSets.DidNotReceiveWithAnyArgs().GetByNameAsync(default!, default);
        _upserted.Should().ContainSingle().Which.Value.Should().Be("Jazz");
        _dispatched.Should().Equal(
            UpdatedEvent("jazz", "Jazz"),
            new SettingUpdatedEvent(ActiveKey, "Jazz", Now));
    }

    [Fact]
    public async Task Handle_RenamingActiveSet_UpsertsPointerSavesOnceAndDispatchesAllEventsOnce()
    {
        using var cts = new CancellationTokenSource();
        var pointer = ActivePointer("JAZZ");
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns(pointer);

        var result = await CreateHandler().Handle(new UpdatePromptSetCommand(Id, " Blues ", true, "old"), cts.Token);

        result.Name.Value.Should().Be("Blues");
        await _promptSets.Received(1).GetByNameAsync(Arg.Is<PromptSetName>(n => n.Value == "Blues"), cts.Token);
        await _settings.Received(1).UpsertAsync(pointer, cts.Token);
        pointer.Value.Should().Be("Blues");
        pointer.UpdatedAt.Should().Be(Now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _dispatcher.Received(1).DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        Received.InOrder(() =>
        {
            _promptSets.UpdateAsync(_existing, cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        _dispatched.Should().Equal(
            UpdatedEvent("jazz", "Blues"),
            new SettingUpdatedEvent(ActiveKey, "Blues", Now));
        _existing.DomainEvents.Should().BeEmpty();
        pointer.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_RenamingDefaultSetWhenPointerAbsent_CreatesPointerWithNewName()
    {
        var defaultSet = Set(Id, "Default");
        _promptSets.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns(defaultSet);
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns((AppSetting?)null);

        await CreateHandler().Handle(new UpdatePromptSetCommand(Id, "Blues", true, "template"), CancellationToken.None);

        var created = _upserted.Should().ContainSingle().Subject;
        created.Key.Should().Be(ActiveKey);
        created.Value.Should().Be("Blues");
        _dispatched.Should().Equal(
            UpdatedEvent("Default", "Blues"),
            new SettingUpdatedEvent(ActiveKey, "Blues", Now));
        created.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_RenamingNonActiveSet_LeavesPointerAlone()
    {
        GivenActivePointer("Other");

        await CreateHandler().Handle(new UpdatePromptSetCommand(Id, "Blues", true, "old"), CancellationToken.None);

        await _settings.DidNotReceiveWithAnyArgs().UpsertAsync(default!, default);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _dispatched.Should().Equal(UpdatedEvent("jazz", "Blues"));
    }
}
