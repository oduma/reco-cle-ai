using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Pipeline.Planning;
using static ConCal.Tests.Pipeline.Planning.Songs;

namespace ConCal.Tests.Pipeline.Planning;

public sealed class UpstreamDependencyGuardTests
{
    private static readonly FilteringOptions Filtering = new();

    private static readonly ClementineSong FullyTagged =
        Song("full", artist: "Artist", albumArtist: "Album Artist", album: "Album", composer: "Composer");

    private static Dictionary<string, CreditDecomposition> Credits(params string[] keys)
        => keys.ToDictionary(k => k, k => new CreditDecomposition(k, k, [k], []), StringComparer.Ordinal);

    private static Dictionary<string, AlbumCuratorResult> Albums(params string[] keys)
        => keys.ToDictionary(k => k, k => new AlbumCuratorResult(k, k, []), StringComparer.Ordinal);

    private static (IReadOnlyList<ClementineSong> Eligible, IReadOnlyList<ClementineSong> Skipped) Partition(
        IReadOnlyList<ClementineSong> songs,
        Dictionary<string, CreditDecomposition> credits,
        Dictionary<string, AlbumCuratorResult> albums)
        => UpstreamDependencyGuard.Partition(songs, credits, albums, Filtering);

    [Fact]
    public void AllKeysPresent_IsEligible()
    {
        var (eligible, skipped) = Partition(
            [FullyTagged], Credits("artist", "album artist", "composer"), Albums("album"));

        eligible.Should().Equal(FullyTagged);
        skipped.Should().BeEmpty();
    }

    [Theory]
    [InlineData("artist")]
    [InlineData("album artist")]
    [InlineData("composer")]
    public void MissingCreditKey_IsSkipped(string missing)
    {
        var present = new[] { "artist", "album artist", "composer" }.Where(k => k != missing).ToArray();

        var (eligible, skipped) = Partition([FullyTagged], Credits(present), Albums("album"));

        eligible.Should().BeEmpty();
        skipped.Should().Equal(FullyTagged);
    }

    [Fact]
    public void MissingAlbumKey_IsSkipped()
    {
        var (eligible, skipped) = Partition(
            [FullyTagged], Credits("artist", "album artist", "composer"), Albums());

        eligible.Should().BeEmpty();
        skipped.Should().Equal(FullyTagged);
    }

    [Fact]
    public void IgnoredVariousArtistsAlbumArtist_IsNotRequired()
    {
        var song = Song("va", artist: "Artist", albumArtist: "Various Artists", album: "Album");

        var (eligible, skipped) = Partition([song], Credits("artist"), Albums("album"));

        eligible.Should().Equal(song);
        skipped.Should().BeEmpty();
    }

    [Fact]
    public void UntaggedSong_IsAlwaysEligible()
    {
        var song = Song("bare");

        var (eligible, skipped) = Partition([song], Credits(), Albums());

        eligible.Should().Equal(song);
        skipped.Should().BeEmpty();
    }

    [Fact]
    public void MixedInput_PartitionsPreservingOrder()
    {
        var a = Song("a", artist: "Known");
        var b = Song("b", artist: "Unknown");
        var c = Song("c", album: "Known Album");
        var d = Song("d", album: "Unknown Album");

        var (eligible, skipped) = Partition([a, b, c, d], Credits("known"), Albums("known album"));

        eligible.Should().Equal(a, c);
        skipped.Should().Equal(b, d);
    }
}
