using Reco.Domain.Common;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.LibraryIntegration;

// Contract (Reco.Domain.LibraryIntegration):
//   public sealed class LocalTrackRecord : ValueObject
//   {
//       // track null -> ArgumentNullException;
//       // filePath null/empty/whitespace -> null, otherwise kept verbatim (paths are not trimmed);
//       // durationSeconds negative or NaN -> DomainException (null and 0 allowed).
//       public static LocalTrackRecord Create(TrackIdentity track, string? filePath, double? durationSeconds);
//       public TrackIdentity Track           { get; }
//       public string?       FilePath        { get; }
//       public double?       DurationSeconds { get; }
//   }
//   Equality components: Track, FilePath, DurationSeconds.
public class LocalTrackRecordTests
{
    private static readonly TrackIdentity Track = TrackIdentity.Create("Windowlicker", "Aphex Twin");

    [Fact]
    public void Create_RoundTripsProperties()
    {
        var record = LocalTrackRecord.Create(Track, "/music/aphex/windowlicker.flac", 367.2);

        record.Track.Should().BeSameAs(Track);
        record.FilePath.Should().Be("/music/aphex/windowlicker.flac");
        record.DurationSeconds.Should().Be(367.2);
    }

    [Fact]
    public void Create_NullTrack_ThrowsArgumentNullException()
    {
        Action act = () => LocalTrackRecord.Create(null!, "/a.mp3", 1);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Create_BlankPath_BecomesNull(string? path)
    {
        LocalTrackRecord.Create(Track, path, null).FilePath.Should().BeNull();
    }

    [Fact]
    public void Create_NonBlankPath_IsKeptVerbatim()
    {
        LocalTrackRecord.Create(Track, @"C:\Music\ Odd Folder \a.mp3", null).FilePath
            .Should().Be(@"C:\Music\ Odd Folder \a.mp3");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(210.0)]
    public void Create_NullOrNonNegativeDuration_IsAccepted(double? duration)
    {
        LocalTrackRecord.Create(Track, null, duration).DurationSeconds.Should().Be(duration);
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(-210.0)]
    [InlineData(double.NaN)]
    public void Create_NegativeOrNaNDuration_ThrowsDomainException(double duration)
    {
        Action act = () => LocalTrackRecord.Create(Track, null, duration);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        var a = LocalTrackRecord.Create(TrackIdentity.Create("Windowlicker", "Aphex Twin"), "/a.flac", 1.5);
        var b = LocalTrackRecord.Create(TrackIdentity.Create("Windowlicker", "Aphex Twin"), "/a.flac", 1.5);

        (a == b).Should().BeTrue();
        (a != LocalTrackRecord.Create(Track, "/b.flac", 1.5)).Should().BeTrue();
    }
}
