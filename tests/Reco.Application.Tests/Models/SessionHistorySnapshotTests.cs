// Contract under test (Sub-Issue #32): SessionHistorySnapshot(IReadOnlyList<SessionHistoryTurn> Turns, int? ActiveReplyId).
using Reco.Application.SessionHistory.Models;
using Reco.Domain.SessionHistory;

namespace Reco.Application.Tests.Models;

public class SessionHistorySnapshotTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<SessionHistoryTurn> Turns =
    [
        SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, null),
        SessionHistoryTurn.Create(2, SessionEventType.AiReply, "hello", Now.AddSeconds(3), true, null),
    ];

    [Fact]
    public void Constructor_RoundTripsTurnsAndActiveReply()
    {
        var snapshot = new SessionHistorySnapshot(Turns, 2);

        snapshot.Turns.Should().BeSameAs(Turns);
        snapshot.ActiveReplyId.Should().Be(2);
    }

    [Fact]
    public void Constructor_AllowsAnEmptyConversationWithoutActiveReply()
    {
        var snapshot = new SessionHistorySnapshot([], null);

        snapshot.Turns.Should().BeEmpty();
        snapshot.ActiveReplyId.Should().BeNull();
    }

    [Fact]
    public void Snapshots_SharingTheSameTurnsAndReply_AreEqual()
    {
        var left = new SessionHistorySnapshot(Turns, 2);
        var right = new SessionHistorySnapshot(Turns, 2);

        left.Should().Be(right);
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Snapshots_WithDifferentActiveReply_AreNotEqual()
    {
        new SessionHistorySnapshot(Turns, 2).Should().NotBe(new SessionHistorySnapshot(Turns, null));
    }

    [Fact]
    public void With_ProducesAModifiedCopy()
    {
        var original = new SessionHistorySnapshot(Turns, null);

        var rewound = original with { ActiveReplyId = 2 };

        rewound.ActiveReplyId.Should().Be(2);
        original.ActiveReplyId.Should().BeNull();
    }
}
