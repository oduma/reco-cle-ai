// HTTP contract tests for POST /api/clementine/add (Epic #3 FR-6, AC-11). The launcher gateway is a
// substitute, so no Clementine process is ever started.

using System.Net;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Api.Tests.Controllers;

public sealed class ClementineHttpTests : HttpTestBase
{
    private const string Url = "/api/clementine/add";

    [Fact]
    public async Task Add_Success_Returns200WithEmptyBody_AndForwardsThePaths()
    {
        var response = await PostJsonAsync(Url, new { filePaths = new[] { "/m/a.mp3", "file:///m/b.mp3" } });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
        await Factory.ClementineLauncher.Received(1).AddToPlaylistAsync(
            Arg.Is<IReadOnlyCollection<string>>(p => p.SequenceEqual(new[] { "/m/a.mp3", "file:///m/b.mp3" })),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Add_LauncherFailure_Returns500WithTheLegacyErrorShape()
    {
        Factory.ClementineLauncher.AddToPlaylistAsync(default!, default)
            .ReturnsForAnyArgs(ClementineLaunchResult.Failure("File not found: /m/missing.mp3"));

        var response = await PostJsonAsync(Url, new { filePaths = new[] { "/m/missing.mp3" } });

        (await ShouldBeErrorAsync(response, HttpStatusCode.InternalServerError)).Should().Be("File not found: /m/missing.mp3");
    }

    [Fact]
    public async Task Add_EmptyFilePaths_Returns400ValidationProblem()
    {
        var response = await PostJsonAsync(Url, new { filePaths = Array.Empty<string>() });

        await ShouldBeValidationProblemAsync(response, "FilePaths");
    }
}
