// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #39, Epic #2 FR-2.9):
//   GetActivePromptSetNameQuery : IQuery<string>
//     - ACTIVE_PROMPT_SET_NAME value, or "Default" when absent/blank.
//   SetActivePromptSetCommand(string Name) : ICommand
//   SetActivePromptSetCommandHandler(IPromptSetRepository, IAppSettingsRepository, IUnitOfWork,
//                                    IDomainEventDispatcher, IDateTimeProvider)
//     - blank name -> DomainException (no I/O); missing set -> PromptSetNotFoundException.
//     - existing.Activate(now); pointer upserted with the canonical existing.Name.Value
//       (AppSetting.Create/UpdateValue path); one save; one dispatch of
//       PromptSetActivatedEvent + SettingUpdatedEvent; events cleared.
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

public class ActivePromptSetHandlerTests
{
    private readonly IPromptSetRepository _promptSets = Substitute.For<IPromptSetRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly List<AppSetting> _upserted = [];

    public ActivePromptSetHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _promptSets.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns((PromptSet?)null);
        _settings.UpsertAsync(Arg.Do<AppSetting>(_upserted.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private SetActivePromptSetCommandHandler CreateSetHandler() => new(_promptSets, _settings, _unitOfWork, _dispatcher, _clock);

    // ── GetActivePromptSetNameQuery ──────────────────────────────────────────

    [Fact]
    public async Task GetActive_WhenPointerAbsent_ReturnsDefault()
    {
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns((AppSetting?)null);

        var result = await new GetActivePromptSetNameQueryHandler(_settings).Handle(new GetActivePromptSetNameQuery(), CancellationToken.None);

        result.Should().Be("Default");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetActive_WhenPointerBlank_ReturnsDefault(string blank)
    {
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns(ActivePointer(blank));

        var result = await new GetActivePromptSetNameQueryHandler(_settings).Handle(new GetActivePromptSetNameQuery(), CancellationToken.None);

        result.Should().Be("Default");
    }

    [Fact]
    public async Task GetActive_WhenPointerPresent_ReturnsStoredValue()
    {
        using var cts = new CancellationTokenSource();
        _settings.GetAsync(ActiveKey, cts.Token).Returns(ActivePointer("Jazz"));

        var result = await new GetActivePromptSetNameQueryHandler(_settings).Handle(new GetActivePromptSetNameQuery(), cts.Token);

        result.Should().Be("Jazz");
    }

    // ── SetActivePromptSetCommand ────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SetActive_WithBlankName_ThrowsDomainExceptionWithoutAnyIo(string? blankName)
    {
        var act = () => CreateSetHandler().Handle(new SetActivePromptSetCommand(blankName!), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _promptSets.ReceivedCalls().Should().BeEmpty();
        _settings.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task SetActive_WhenMissing_ThrowsNotFoundWithoutWrites()
    {
        var act = () => CreateSetHandler().Handle(new SetActivePromptSetCommand("Nope"), CancellationToken.None);

        (await act.Should().ThrowAsync<PromptSetNotFoundException>()).Which.Message.Should().Contain("Nope");
        _settings.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task SetActive_WithExistingPointer_StoresCanonicalNameSavesOnceAndDispatchesOnce()
    {
        using var cts = new CancellationTokenSource();
        var jazz = Set(7, "Jazz");
        var pointer = ActivePointer("Default");
        _promptSets.GetByNameAsync(Arg.Is<PromptSetName>(n => n.Value == "jazz"), cts.Token).Returns(jazz);
        _settings.GetAsync(ActiveKey, cts.Token).Returns(pointer);

        await CreateSetHandler().Handle(new SetActivePromptSetCommand("  jazz "), cts.Token);

        await _settings.Received(1).UpsertAsync(pointer, cts.Token);
        pointer.Value.Should().Be("Jazz");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _dispatcher.Received(1).DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        Received.InOrder(() =>
        {
            _settings.UpsertAsync(pointer, cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        _dispatched.Should().Equal(
            new PromptSetActivatedEvent(7, PromptSetName.Create("Jazz"), Now),
            new SettingUpdatedEvent(ActiveKey, "Jazz", Now));
        jazz.DomainEvents.Should().BeEmpty();
        pointer.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task SetActive_WhenPointerAbsent_CreatesPointer()
    {
        _promptSets.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns(Set(7, "Jazz"));
        _settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>()).Returns((AppSetting?)null);

        await CreateSetHandler().Handle(new SetActivePromptSetCommand("Jazz"), CancellationToken.None);

        var created = _upserted.Should().ContainSingle().Subject;
        created.Key.Should().Be(ActiveKey);
        created.Value.Should().Be("Jazz");
        created.UpdatedAt.Should().Be(Now);
        _dispatched.Should().HaveCount(2);
    }
}
