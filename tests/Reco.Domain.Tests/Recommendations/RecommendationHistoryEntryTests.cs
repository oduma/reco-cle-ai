using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class RecommendationHistoryEntry : Entity<int>
//   {
//       // track null -> ArgumentNullException.
//       public static RecommendationHistoryEntry Create(int id, TrackIdentity track, DateTimeOffset recordedAt);
//       public TrackIdentity  Track      { get; }
//       public DateTimeOffset RecordedAt { get; }
//   }
//   Equality: Entity<int> identity semantics (same Id -> equal).
public class RecommendationHistoryEntryTests
{
    private static readonly DateTimeOffset RecordedAt = new(2026, 6, 3, 12, 30, 0, TimeSpan.FromHours(2));

    [Fact]
    public void Create_RoundTripsProperties()
    {
        var track = TrackIdentity.Create("Hey Jude", "The Beatles", "Past Masters");

        var entry = RecommendationHistoryEntry.Create(42, track, RecordedAt);

        entry.Id.Should().Be(42);
        entry.Track.Should().BeSameAs(track);
        entry.RecordedAt.Should().Be(RecordedAt);
    }

    [Fact]
    public void Create_NullTrack_ThrowsArgumentNullException()
    {
        Action act = () => RecommendationHistoryEntry.Create(1, null!, RecordedAt);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void IsEntityOfInt()
    {
        var entry = RecommendationHistoryEntry.Create(1, TrackIdentity.Create("A", "B"), RecordedAt);

        entry.Should().BeAssignableTo<Entity<int>>();
    }

    [Fact]
    public void Equality_SameId_DifferentData_AreEqual()
    {
        var a = RecommendationHistoryEntry.Create(7, TrackIdentity.Create("Hey Jude", "The Beatles"), RecordedAt);
        var b = RecommendationHistoryEntry.Create(7, TrackIdentity.Create("Creep", "Radiohead"), RecordedAt.AddDays(1));

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentId_SameData_AreNotEqual()
    {
        var track = TrackIdentity.Create("Hey Jude", "The Beatles");
        var a = RecommendationHistoryEntry.Create(7, track, RecordedAt);
        var b = RecommendationHistoryEntry.Create(8, track, RecordedAt);

        a.Should().NotBe(b);
        (a != b).Should().BeTrue();
    }
}
