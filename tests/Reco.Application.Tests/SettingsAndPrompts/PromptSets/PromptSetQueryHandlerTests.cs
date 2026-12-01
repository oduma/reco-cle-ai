// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #39, Epic #2 FR-2.5):
//   GetAllPromptSetsQuery -> IReadOnlyList<PromptSet>, ordered by name (ordinal ignore-case)
//     even when the repository returns them unordered.
//   GetPromptSetByIdQuery(int Id) -> PromptSet? (repository pass-through).
//   GetPromptSetByNameQuery(string Name) -> PromptSet?; the name is trimmed via PromptSetName;
//     a null/blank name returns null without touching the repository (lookup, not validation).
// -----------------------------------------------------------------------------
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.SettingsAndPrompts.PromptSets.PromptSetTestData;

namespace Reco.Application.Tests.SettingsAndPrompts.PromptSets;

public class PromptSetQueryHandlerTests
{
    private readonly IPromptSetRepository _repository = Substitute.For<IPromptSetRepository>();

    [Fact]
    public async Task GetAll_OrdersByNameIgnoringCase_EvenWhenRepositoryIsUnordered()
    {
        using var cts = new CancellationTokenSource();
        var zebra = Set(1, "zebra");
        var alpha = Set(2, "Alpha");
        var beta = Set(3, "beta");
        _repository.GetAllAsync(cts.Token).Returns([zebra, beta, alpha]);

        var result = await new GetAllPromptSetsQueryHandler(_repository).Handle(new GetAllPromptSetsQuery(), cts.Token);

        result.Should().Equal(alpha, beta, zebra);
    }

    [Fact]
    public async Task GetAll_WithNoSets_ReturnsEmpty()
    {
        _repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns([]);

        var result = await new GetAllPromptSetsQueryHandler(_repository).Handle(new GetAllPromptSetsQuery(), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetById_WhenFound_ReturnsSet()
    {
        using var cts = new CancellationTokenSource();
        var set = Set(7, "Jazz");
        _repository.GetByIdAsync(7, cts.Token).Returns(set);

        var result = await new GetPromptSetByIdQueryHandler(_repository).Handle(new GetPromptSetByIdQuery(7), cts.Token);

        result.Should().BeSameAs(set);
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsNull()
    {
        _repository.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns((PromptSet?)null);

        var result = await new GetPromptSetByIdQueryHandler(_repository).Handle(new GetPromptSetByIdQuery(99), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByName_TrimsNameAndReturnsSet()
    {
        using var cts = new CancellationTokenSource();
        var set = Set(7, "Jazz");
        _repository.GetByNameAsync(PromptSetName.Create("jazz"), cts.Token).Returns(set);

        var result = await new GetPromptSetByNameQueryHandler(_repository).Handle(new GetPromptSetByNameQuery("  jazz  "), cts.Token);

        result.Should().BeSameAs(set);
        await _repository.Received(1).GetByNameAsync(Arg.Is<PromptSetName>(n => n.Value == "jazz"), cts.Token);
    }

    [Fact]
    public async Task GetByName_WhenMissing_ReturnsNull()
    {
        _repository.GetByNameAsync(Arg.Any<PromptSetName>(), Arg.Any<CancellationToken>()).Returns((PromptSet?)null);

        var result = await new GetPromptSetByNameQueryHandler(_repository).Handle(new GetPromptSetByNameQuery("Nope"), CancellationToken.None);

        result.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetByName_WithBlankName_ReturnsNullWithoutQuerying(string? blankName)
    {
        var result = await new GetPromptSetByNameQueryHandler(_repository).Handle(new GetPromptSetByNameQuery(blankName!), CancellationToken.None);

        result.Should().BeNull();
        _repository.ReceivedCalls().Should().BeEmpty();
    }
}
