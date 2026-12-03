using ConCal.Abstractions;
using ConCal.Domain;

namespace ConCal.Tests.Abstractions;

public sealed class ClementineLibraryReaderSubstitutionTests
{
    [Fact]
    public async Task ReadAllSongsAsync_Substituted_ReturnsConfiguredSongsAndIsReceived()
    {
        var reader = Substitute.For<IClementineLibraryReader>();
        IReadOnlyList<ClementineSong> songs =
        [
            new("/music/a.flac", "Title", "Artist", "Album Artist", "Album", "Composer"),
        ];
        using var cts = new CancellationTokenSource();
        reader.ReadAllSongsAsync(cts.Token).Returns(songs);

        var result = await reader.ReadAllSongsAsync(cts.Token);

        result.Should().BeSameAs(songs);
        await reader.Received(1).ReadAllSongsAsync(cts.Token);
    }

    [Fact]
    public async Task ReadAllSongsAsync_CalledWithoutToken_UsesDefaultToken()
    {
        var reader = Substitute.For<IClementineLibraryReader>();
        reader.ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<ClementineSong>());

        var result = await reader.ReadAllSongsAsync();

        result.Should().BeEmpty();
        await reader.Received(1).ReadAllSongsAsync(CancellationToken.None);
    }
}
