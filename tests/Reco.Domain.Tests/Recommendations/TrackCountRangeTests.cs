using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class TrackCountRange : ValueObject
//   {
//       // minTracks < 1 -> DomainException; maxTracks < minTracks -> DomainException.
//       public static TrackCountRange Create(int minTracks, int maxTracks);
//       public int MinTracks { get; }
//       public int MaxTracks { get; }
//   }
//   Equality components: MinTracks, MaxTracks.
public class TrackCountRangeTests
{
    [Theory]
    [InlineData(0, 5)]
    [InlineData(-1, 5)]
    [InlineData(int.MinValue, 1)]
    public void Create_MinBelowOne_ThrowsDomainException(int min, int max)
    {
        Action act = () => TrackCountRange.Create(min, max);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(5, 4)]
    [InlineData(10, 0)]
    [InlineData(1, -1)]
    public void Create_MaxBelowMin_ThrowsDomainException(int min, int max)
    {
        Action act = () => TrackCountRange.Create(min, max);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(7, 7)]
    public void Create_MinEqualsMax_IsAccepted(int min, int max)
    {
        var range = TrackCountRange.Create(min, max);

        range.MinTracks.Should().Be(min);
        range.MaxTracks.Should().Be(max);
    }

    [Fact]
    public void Create_DefaultSettings_ExposesValues()
    {
        var range = TrackCountRange.Create(10, 20);

        range.MinTracks.Should().Be(10);
        range.MaxTracks.Should().Be(20);
    }

    [Fact]
    public void Equality_ByMinAndMax()
    {
        TrackCountRange.Create(10, 20).Should().Be(TrackCountRange.Create(10, 20));
        TrackCountRange.Create(10, 20).Should().NotBe(TrackCountRange.Create(10, 21));
        TrackCountRange.Create(10, 20).Should().NotBe(TrackCountRange.Create(11, 20));
    }
}
