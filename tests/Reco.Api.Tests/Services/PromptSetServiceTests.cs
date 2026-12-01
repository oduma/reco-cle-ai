// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #43, Epic #2 FR-5.4) - legacy IPromptSetService bridge.
//
//   PromptSetService(IServiceScopeFactory) is Singleton-safe: every method opens its own async
//   scope, resolves MediatR ISender, sends the matching #39 request and disposes the scope.
//   Domain PromptSet maps 1:1 to Reco.Api.Models.PromptSet
//   (Id, Name.Value, UseSession, Template.Text); a null result stays null.
// ─────────────────────────────────────────────────────────────────────────────

using MediatR;
using Reco.Api.Services;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.SettingsAndPrompts;
using ApiPromptSet = Reco.Api.Models.PromptSet;
using DomainPromptSet = Reco.Domain.SettingsAndPrompts.PromptSet;

namespace Reco.Api.Tests.Services;

public sealed class PromptSetServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ScopeFactoryStub _scopes = new();
    private readonly PromptSetService _sut;

    public PromptSetServiceTests()
    {
        _scopes.With(_sender);
        _sut = new PromptSetService(_scopes.Factory);
    }

    private static DomainPromptSet Domain(int id, string name, bool useSession, string prompt) =>
        DomainPromptSet.Create(id, PromptSetName.Create(name), useSession, PromptTemplate.Create(prompt), Now);

    private void ShouldHaveUsedExactlyOneScope()
    {
        _scopes.Created.Should().Be(1);
        _scopes.Disposed.Should().Be(1);
    }

    [Fact]
    public async Task GetAllAsync_SendsQuery_AndMapsEverySet()
    {
        IReadOnlyList<DomainPromptSet> sets = [Domain(1, "Default", true, "p1"), Domain(2, "Jazz", false, "")];
        _sender.Send(new GetAllPromptSetsQuery(), Arg.Any<CancellationToken>()).Returns(sets);

        var result = await _sut.GetAllAsync();

        result.Should().Equal(new ApiPromptSet(1, "Default", true, "p1"), new ApiPromptSet(2, "Jazz", false, ""));
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEmpty_WhenNoSets()
    {
        _sender.Send(new GetAllPromptSetsQuery(), Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<DomainPromptSet>)[]);

        var result = await _sut.GetAllAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByNameAsync_SendsQuery_AndMapsResult()
    {
        _sender.Send(new GetPromptSetByNameQuery("Jazz"), Arg.Any<CancellationToken>())
            .Returns(Domain(2, "Jazz", false, "smooth"));

        var result = await _sut.GetByNameAsync("Jazz");

        result.Should().Be(new ApiPromptSet(2, "Jazz", false, "smooth"));
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task GetByNameAsync_ReturnsNull_WhenNotFound()
    {
        _sender.Send(new GetPromptSetByNameQuery("Nope"), Arg.Any<CancellationToken>())
            .Returns((DomainPromptSet?)null);

        var result = await _sut.GetByNameAsync("Nope");

        result.Should().BeNull();
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task GetByIdAsync_SendsQuery_AndMapsResult()
    {
        _sender.Send(new GetPromptSetByIdQuery(7), Arg.Any<CancellationToken>())
            .Returns(Domain(7, "Rock", true, "loud"));

        var result = await _sut.GetByIdAsync(7);

        result.Should().Be(new ApiPromptSet(7, "Rock", true, "loud"));
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        _sender.Send(new GetPromptSetByIdQuery(99), Arg.Any<CancellationToken>())
            .Returns((DomainPromptSet?)null);

        var result = await _sut.GetByIdAsync(99);

        result.Should().BeNull();
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task CreateAsync_SendsCommand_AndMapsResult()
    {
        _sender.Send(new CreatePromptSetCommand("Jazz", false, "smooth"), Arg.Any<CancellationToken>())
            .Returns(Domain(3, "Jazz", false, "smooth"));

        var result = await _sut.CreateAsync("Jazz", false, "smooth");

        result.Should().Be(new ApiPromptSet(3, "Jazz", false, "smooth"));
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task CreateAsync_PropagatesConflict_AndDisposesScope()
    {
        _sender.Send(Arg.Any<CreatePromptSetCommand>(), Arg.Any<CancellationToken>())
            .Returns<DomainPromptSet>(_ => throw new PromptSetConflictException("Jazz"));

        var act = () => _sut.CreateAsync("Jazz", false, "smooth");

        await act.Should().ThrowAsync<PromptSetConflictException>();
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task UpdateAsync_SendsCommand_AndMapsResult()
    {
        _sender.Send(new UpdatePromptSetCommand(4, "Blues", true, "sad"), Arg.Any<CancellationToken>())
            .Returns(Domain(4, "Blues", true, "sad"));

        var result = await _sut.UpdateAsync(4, "Blues", true, "sad");

        result.Should().Be(new ApiPromptSet(4, "Blues", true, "sad"));
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task DeleteAsync_SendsCommand()
    {
        await _sut.DeleteAsync(5);

        await _sender.Received(1).Send(new DeletePromptSetCommand(5), Arg.Any<CancellationToken>());
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task DeleteAsync_PropagatesNotFound_AndDisposesScope()
    {
        _sender.Send(Arg.Any<DeletePromptSetCommand>(), Arg.Any<CancellationToken>())
            .Returns(_ => throw new PromptSetNotFoundException(5));

        var act = () => _sut.DeleteAsync(5);

        await act.Should().ThrowAsync<PromptSetNotFoundException>();
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task GetActivePromptSetNameAsync_SendsQuery()
    {
        _sender.Send(new GetActivePromptSetNameQuery(), Arg.Any<CancellationToken>()).Returns("Jazz");

        var result = await _sut.GetActivePromptSetNameAsync();

        result.Should().Be("Jazz");
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task SetActivePromptSetNameAsync_SendsCommand()
    {
        await _sut.SetActivePromptSetNameAsync("Jazz");

        await _sender.Received(1).Send(new SetActivePromptSetCommand("Jazz"), Arg.Any<CancellationToken>());
        ShouldHaveUsedExactlyOneScope();
    }

    [Fact]
    public async Task EveryCall_OpensAndDisposesItsOwnScope()
    {
        await _sut.GetActivePromptSetNameAsync();
        await _sut.SetActivePromptSetNameAsync("Default");
        await _sut.DeleteAsync(1);

        _scopes.Created.Should().Be(3);
        _scopes.Disposed.Should().Be(3);
    }
}
