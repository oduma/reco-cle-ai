using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.LibraryIntegration.Commands;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Api.Tests.Controllers;

public class ClementineControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ClementineController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public ClementineControllerTests() => _sut = new ClementineController(_sender);

    private static AddToPlaylistRequest Request(params string[] paths) => new() { FilePaths = [.. paths] };

    [Fact]
    public async Task AddToPlaylist_Success_Returns200_AndForwardsThePaths()
    {
        _sender.Send(Arg.Any<AddTracksToPlaylistCommand>(), _ct).Returns(ClementineLaunchResult.Success);

        var result = await _sut.AddToPlaylist(Request("/m/a.mp3", "file:///m/b.mp3"), _ct);

        result.Should().BeOfType<OkResult>();
        await _sender.Received(1).Send(
            Arg.Is<AddTracksToPlaylistCommand>(c => c.FilePaths.SequenceEqual(new[] { "/m/a.mp3", "file:///m/b.mp3" })),
            _ct);
    }

    [Fact]
    public async Task AddToPlaylist_Failure_Returns500WithTheLegacyErrorShape()
    {
        _sender.Send(Arg.Any<AddTracksToPlaylistCommand>(), _ct)
            .Returns(ClementineLaunchResult.Failure("File not found: /m/missing.mp3"));

        var result = await _sut.AddToPlaylist(Request("/m/missing.mp3"), _ct);

        var obj = result.Should().BeOfType<ObjectResult>().Subject;
        obj.StatusCode.Should().Be(500);
        JsonSerializer.Serialize(obj.Value).Should().Be(JsonSerializer.Serialize(new { error = "File not found: /m/missing.mp3" }));
    }

    [Fact]
    public async Task AddToPlaylist_Cancellation_IsRethrown()
    {
        _sender.Send(Arg.Any<AddTracksToPlaylistCommand>(), _ct).ThrowsAsync(new OperationCanceledException());

        var act = () => _sut.AddToPlaylist(Request("/m/a.mp3"), _ct);

        await act.Should().ThrowExactlyAsync<OperationCanceledException>();
    }
}
