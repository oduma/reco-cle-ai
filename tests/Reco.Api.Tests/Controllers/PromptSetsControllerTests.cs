using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Api.Tests.Controllers;

public class PromptSetsControllerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly PromptSetsController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public PromptSetsControllerTests() => _sut = new PromptSetsController(_sender);

    private static PromptSet Set(int id, string name, bool useSession = true, string prompt = "p") =>
        PromptSet.Create(id, PromptSetName.Create(name), useSession, PromptTemplate.Create(prompt), Now);

    private static string ErrorJson(object? value) => JsonSerializer.Serialize(value);

    // ── GetAll ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAll_ReturnsOkWithDtosInHandlerOrder()
    {
        IReadOnlyList<PromptSet> sets = [Set(2, "Alpha", false, "a"), Set(1, "Default", true, "")];
        _sender.Send(Arg.Any<GetAllPromptSetsQuery>(), _ct).Returns(sets);

        var result = await _sut.GetAll(_ct);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(
            new[] { new PromptSetDto(2, "Alpha", false, "a"), new PromptSetDto(1, "Default", true, "") },
            o => o.WithStrictOrdering());
    }

    // ── Create ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Create_ReturnsCreatedAtGetAll_WithDto()
    {
        _sender.Send(Arg.Any<CreatePromptSetCommand>(), _ct).Returns(Set(7, "Night", false, "Be moody."));

        var result = await _sut.Create(new CreatePromptSetRequest(" Night ", false, "Be moody."), _ct);

        var created = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(PromptSetsController.GetAll));
        created.Value.Should().Be(new PromptSetDto(7, "Night", false, "Be moody."));
        await _sender.Received(1).Send(new CreatePromptSetCommand(" Night ", false, "Be moody."), _ct);
    }

    [Fact]
    public async Task Create_Conflict_Returns409WithError()
    {
        _sender.Send(Arg.Any<CreatePromptSetCommand>(), _ct).ThrowsAsync(new PromptSetConflictException("Night"));

        var result = await _sut.Create(new CreatePromptSetRequest("night", true, ""), _ct);

        ErrorJson(result.Should().BeOfType<ConflictObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "A prompt set named 'Night' already exists." }));
    }

    [Fact]
    public async Task Create_DomainException_Returns400WithError()
    {
        _sender.Send(Arg.Any<CreatePromptSetCommand>(), _ct).ThrowsAsync(new DomainException("Prompt set name is required."));

        var result = await _sut.Create(new CreatePromptSetRequest(" ", true, ""), _ct);

        ErrorJson(result.Should().BeOfType<BadRequestObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Prompt set name is required." }));
    }

    // ── Update ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Update_ReturnsOkWithDto()
    {
        _sender.Send(Arg.Any<UpdatePromptSetCommand>(), _ct).Returns(Set(3, "Deep Focus", false, "Calm."));

        var result = await _sut.Update(3, new UpdatePromptSetRequest("Deep Focus", false, "Calm."), _ct);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(new PromptSetDto(3, "Deep Focus", false, "Calm."));
        await _sender.Received(1).Send(new UpdatePromptSetCommand(3, "Deep Focus", false, "Calm."), _ct);
    }

    [Fact]
    public async Task Update_NotFound_Returns404WithError()
    {
        _sender.Send(Arg.Any<UpdatePromptSetCommand>(), _ct).ThrowsAsync(new PromptSetNotFoundException(3));

        var result = await _sut.Update(3, new UpdatePromptSetRequest("X", true, ""), _ct);

        ErrorJson(result.Should().BeOfType<NotFoundObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Prompt set with id 3 was not found." }));
    }

    [Fact]
    public async Task Update_Conflict_Returns409WithError()
    {
        _sender.Send(Arg.Any<UpdatePromptSetCommand>(), _ct).ThrowsAsync(new PromptSetConflictException("Default"));

        var result = await _sut.Update(3, new UpdatePromptSetRequest("default", true, ""), _ct);

        ErrorJson(result.Should().BeOfType<ConflictObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "A prompt set named 'Default' already exists." }));
    }

    [Fact]
    public async Task Update_DomainException_Returns400WithError()
    {
        _sender.Send(Arg.Any<UpdatePromptSetCommand>(), _ct).ThrowsAsync(new DomainException("Prompt set name is required."));

        var result = await _sut.Update(3, new UpdatePromptSetRequest(" ", true, ""), _ct);

        ErrorJson(result.Should().BeOfType<BadRequestObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Prompt set name is required." }));
    }

    // ── Delete ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var result = await _sut.Delete(4, _ct);

        result.Should().BeOfType<NoContentResult>();
        await _sender.Received(1).Send(new DeletePromptSetCommand(4), _ct);
    }

    [Fact]
    public async Task Delete_NotFound_Returns404WithError()
    {
        _sender.Send(Arg.Any<DeletePromptSetCommand>(), _ct).ThrowsAsync(new PromptSetNotFoundException(4));

        var result = await _sut.Delete(4, _ct);

        ErrorJson(result.Should().BeOfType<NotFoundObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Prompt set with id 4 was not found." }));
    }

    // ── Active ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetActive_ReturnsOkWithName()
    {
        _sender.Send(Arg.Any<GetActivePromptSetNameQuery>(), _ct).Returns("Default");

        var result = await _sut.GetActive(_ct);

        ErrorJson(result.Should().BeOfType<OkObjectResult>().Subject.Value).Should().Be(JsonSerializer.Serialize(new { name = "Default" }));
    }

    [Fact]
    public async Task SetActive_ReturnsNoContent()
    {
        var result = await _sut.SetActive(new SetActivePromptSetRequest("Focus"), _ct);

        result.Should().BeOfType<NoContentResult>();
        await _sender.Received(1).Send(new SetActivePromptSetCommand("Focus"), _ct);
    }

    [Fact]
    public async Task SetActive_NotFound_Returns404WithError()
    {
        _sender.Send(Arg.Any<SetActivePromptSetCommand>(), _ct).ThrowsAsync(new PromptSetNotFoundException("Nope"));

        var result = await _sut.SetActive(new SetActivePromptSetRequest("Nope"), _ct);

        ErrorJson(result.Should().BeOfType<NotFoundObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Prompt set 'Nope' was not found." }));
    }

    [Fact]
    public async Task SetActive_DomainException_Returns400WithError()
    {
        _sender.Send(Arg.Any<SetActivePromptSetCommand>(), _ct).ThrowsAsync(new DomainException("Prompt set name is required."));

        var result = await _sut.SetActive(new SetActivePromptSetRequest(" "), _ct);

        ErrorJson(result.Should().BeOfType<BadRequestObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Prompt set name is required." }));
    }
}
