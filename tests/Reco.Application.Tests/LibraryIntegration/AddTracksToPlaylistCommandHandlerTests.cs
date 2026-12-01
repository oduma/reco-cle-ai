// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #49, Epic #3):
//   sealed record AddTracksToPlaylistCommand(IReadOnlyCollection<string> FilePaths) : ICommand<ClementineLaunchResult>
//   AddTracksToPlaylistCommandHandler(IClementineLauncherGateway) passes the paths and the token to the
//   launcher and returns its ClementineLaunchResult unchanged (success and failure).
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Commands;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.Tests.LibraryIntegration;

public class AddTracksToPlaylistCommandHandlerTests
{
    private readonly IClementineLauncherGateway _launcher = Substitute.For<IClementineLauncherGateway>();

    [Fact]
    public async Task Success_IsPassedThrough()
    {
        string[] paths = ["/music/a.flac", "file:///music/b.mp3"];
        using var cts = new CancellationTokenSource();
        _launcher.AddToPlaylistAsync(paths, cts.Token).Returns(ClementineLaunchResult.Success);

        var result = await new AddTracksToPlaylistCommandHandler(_launcher)
            .Handle(new AddTracksToPlaylistCommand(paths), cts.Token);

        result.Should().BeSameAs(ClementineLaunchResult.Success);
        await _launcher.Received(1).AddToPlaylistAsync(paths, cts.Token);
    }

    [Fact]
    public async Task Failure_IsPassedThrough()
    {
        var failure = ClementineLaunchResult.Failure("Track file not found.");
        _launcher.AddToPlaylistAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(failure);

        var result = await new AddTracksToPlaylistCommandHandler(_launcher)
            .Handle(new AddTracksToPlaylistCommand([]), CancellationToken.None);

        result.Should().BeSameAs(failure);
    }
}
