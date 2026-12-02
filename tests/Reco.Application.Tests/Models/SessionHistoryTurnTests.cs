// Contract under test (Sub-Issue #32): SessionHistoryTurn.Create accepts only
// SessionEventType.UserChat / AiReply (null and every other type throw ArgumentException).
// Sub-Issue #70: optional trailing ChatMode? mode = null; null becomes ChatMode.Recommend (Mode is never null).
using Reco.Application.SessionHistory.Models;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;

namespace Reco.Application.Tests.Models;

public class SessionHistoryTurnTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_UserChat_RoundTripsEveryProperty()
    {
        var turn = SessionHistoryTurn.Create(4, SessionEventType.UserChat, "something moody", Now, false, Mood.Noir);

        turn.EventId.Should().Be(4);
        turn.EventType.Should().Be(SessionEventType.UserChat);
        turn.Text.Should().Be("something moody");
        turn.Timestamp.Should().Be(Now);
        turn.HasSuggestions.Should().BeFalse();
        turn.Mood.Should().Be(Mood.Noir);
    }

    [Fact]
    public void Create_AiReply_RoundTripsEveryProperty()
    {
        var turn = SessionHistoryTurn.Create(5, SessionEventType.AiReply, "Try Portishead.", Now, true, null);

        turn.EventId.Should().Be(5);
        turn.EventType.Should().Be(SessionEventType.AiReply);
        turn.Text.Should().Be("Try Portishead.");
        turn.Timestamp.Should().Be(Now);
        turn.HasSuggestions.Should().BeTrue();
        turn.Mood.Should().BeNull();
    }

    // ── Mode (Sub-Issue #70, Epic #65 FR-5) ─────────────────────────────────

    [Fact]
    public void Create_WithoutAMode_DefaultsToRecommend()
    {
        SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, null)
            .Mode.Should().BeSameAs(ChatMode.Recommend);
        SessionHistoryTurn.Create(2, SessionEventType.AiReply, "reply", Now, true, null, null)
            .Mode.Should().BeSameAs(ChatMode.Recommend);
    }

    [Fact]
    public void Create_WithAMode_KeepsIt()
    {
        SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, Mood.Noir, ChatMode.Discuss)
            .Mode.Should().BeSameAs(ChatMode.Discuss);
        SessionHistoryTurn.Create(2, SessionEventType.AiReply, "reply", Now, false, null, ChatMode.Recommend)
            .Mode.Should().BeSameAs(ChatMode.Recommend);
    }

    [Fact]
    public void Turns_WithDifferentModes_AreNotEqual()
    {
        var recommend = SessionHistoryTurn.Create(1, SessionEventType.AiReply, "r", Now, false, null);
        var discuss = SessionHistoryTurn.Create(1, SessionEventType.AiReply, "r", Now, false, null, ChatMode.Discuss);

        recommend.Should().NotBe(discuss);
        recommend.Should().Be(SessionHistoryTurn.Create(1, SessionEventType.AiReply, "r", Now, false, null, ChatMode.Recommend));
    }

    public static TheoryData<SessionEventType?> RejectedEventTypes() => new()
    {
        SessionEventType.TrackAdded,
        SessionEventType.TrackYouTube,
        SessionEventType.TrackSuggestions,
        null,
    };

    [Theory]
    [MemberData(nameof(RejectedEventTypes))]
    public void Create_WithANonConversationalType_Throws(SessionEventType? eventType)
    {
        var act = () => SessionHistoryTurn.Create(1, eventType!, "text", Now, false, null);

        act.Should().Throw<ArgumentException>().WithParameterName("eventType");
    }

    [Fact]
    public void Turns_WithEqualValues_AreEqual()
    {
        var left = SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, Mood.Poetic);
        var right = SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, Mood.Poetic);

        left.Should().Be(right);
        (left == right).Should().BeTrue();
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Turns_WithDifferentValues_AreNotEqual()
    {
        var left = SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, Mood.Poetic);
        var right = SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, Mood.Chaotic);

        left.Should().NotBe(right);
        (left != right).Should().BeTrue();
    }
}
