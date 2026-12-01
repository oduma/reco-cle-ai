// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #39, Epic #2 FR-2.6):
//   CreatePromptSetCommand(string Name, bool UseSession, string? RecommendationPrompt) : ICommand<PromptSet>
//   CreatePromptSetCommandHandler(IPromptSetRepository, IDateTimeProvider)
//     - blank name -> DomainException before any repository call.
//     - null prompt -> empty template.
//     - existing name (case-insensitive lookup) -> PromptSetConflictException, nothing added.
//     - PromptSet.Create(0, ...) + AddAsync (flushes, returns id); returns a set rebuilt with that id.
//     - No SaveChangesAsync / dispatch: AddAsync flushes and creation raises no events.
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.SettingsAndPrompts.PromptSets.PromptSetTestData;

namespace Reco.Application.Tests.SettingsAndPrompts.PromptSets;

public class CreatePromptSetCommandHandlerTests
{
    private readonly IPromptSetRepository _repository = Substitute.For<IPromptSetRepository>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<PromptSet> _added = [];

    public CreatePromptSetCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _repository.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns((PromptSet?)null);
        _repository.AddAsync(Arg.Do<PromptSet>(_added.Add), Arg.Any<CancellationToken>()).Returns(17);
    }

    private CreatePromptSetCommandHandler CreateHandler() => new(_repository, _clock);

    [Fact]
    public async Task Handle_WithValidInput_AddsTransientSetAndReturnsItWithGeneratedId()
    {
        using var cts = new CancellationTokenSource();

        var result = await CreateHandler().Handle(new CreatePromptSetCommand("  Jazz  ", false, "Play {minTracks}"), cts.Token);

        var added = _added.Should().ContainSingle().Subject;
        added.Id.Should().Be(0);
        added.Name.Value.Should().Be("Jazz");
        await _repository.Received(1).GetByNameAsync(Arg.Is<PromptSetName>(n => n.Value == "Jazz"), cts.Token);
        await _repository.Received(1).AddAsync(added, cts.Token);

        result.Id.Should().Be(17);
        result.Name.Value.Should().Be("Jazz");
        result.UseSession.Should().BeFalse();
        result.Template.Text.Should().Be("Play {minTracks}");
        result.CreatedAt.Should().Be(Now);
        result.UpdatedAt.Should().Be(Now);
        result.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithNullPrompt_UsesEmptyTemplate()
    {
        var result = await CreateHandler().Handle(new CreatePromptSetCommand("Jazz", true, null), CancellationToken.None);

        result.Template.Text.Should().BeEmpty();
        result.UseSession.Should().BeTrue();
        _added.Should().ContainSingle().Which.Template.Text.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WithBlankName_ThrowsDomainExceptionWithoutRepositoryCalls(string? blankName)
    {
        var act = () => CreateHandler().Handle(new CreatePromptSetCommand(blankName!, true, "x"), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _repository.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithDuplicateName_ThrowsConflictAndAddsNothing()
    {
        _repository.GetByNameAsync(Arg.Is<PromptSetName>(n => n.Equals(PromptSetName.Create("jazz"))), Arg.Any<CancellationToken>())
            .Returns(Set(3, "Jazz"));

        var act = () => CreateHandler().Handle(new CreatePromptSetCommand("JAZZ", true, "x"), CancellationToken.None);

        (await act.Should().ThrowAsync<PromptSetConflictException>()).Which.Message.Should().Contain("JAZZ");
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }
}
