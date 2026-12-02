using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;

namespace Reco.Domain.Tests.SessionHistory;

// Contract (Reco.Domain.SessionHistory):
//   public sealed class SessionEvent : Entity<int>
//   {
//       public const string DefaultUserLabel = "me";       // legacy SessionHistoryService.UserLabel / user_label default
//
//       public SessionEventType EventType         { get; }
//       public DateTimeOffset   Timestamp         { get; }
//       public string           UserLabel         { get; } // DefaultUserLabel unless a non-blank label is given (trimmed)
//       public string           PromptSetName     { get; } // trimmed, non-blank
//       public string?          Content           { get; } // verbatim (not trimmed); null for track interactions
//       public TrackIdentity?   Track             { get; } // only for track interactions
//       public double?          DurationSeconds   { get; } // only for track interactions; >= 0, NaN rejected
//       public bool             IsActive          { get; } // true on creation
//       public int?             ConversationBlock { get; } // null on creation, except track-suggestions (= aiReplyId)
//       public Mood?            Mood              { get; } // only for user-chat; null stays null
//       public ChatMode?        ChatMode          { get; } // only for user-chat / ai-reply (#69); null stays null
//
//       // Common rules for every factory:
//       //   promptSetName null/blank -> DomainException; userLabel null/blank -> "me", otherwise trimmed.
//       // content null/blank -> DomainException.
//       public static SessionEvent CreateUserChat(int id, DateTimeOffset timestamp, string? promptSetName,
//           string? content, Mood? mood = null, string? userLabel = null, ChatMode? chatMode = null);
//       // content null/blank -> DomainException.
//       public static SessionEvent CreateAiReply(int id, DateTimeOffset timestamp, string? promptSetName,
//           string? content, string? userLabel = null, ChatMode? chatMode = null);
//       // eventType/track null -> ArgumentNullException; eventType not IsClientLoggable -> DomainException;
//       // durationSeconds negative or NaN -> DomainException (null allowed).
//       public static SessionEvent CreateTrackInteraction(int id, SessionEventType eventType, DateTimeOffset timestamp,
//           string? promptSetName, TrackIdentity track, double? durationSeconds, string? userLabel = null);
//       // content (serialized track list) null/blank -> DomainException; aiReplyId <= 0 -> DomainException.
//       // ConversationBlock is set to aiReplyId.
//       public static SessionEvent CreateTrackSuggestions(int id, DateTimeOffset timestamp, string? promptSetName,
//           string? content, int aiReplyId, string? userLabel = null);
//
//       public void AssignToBlock(int blockId); // blockId <= 0 -> DomainException; sets ConversationBlock
//       public void Deactivate();               // IsActive = false; idempotent
//   }
public class SessionEventTests
{
    private static readonly DateTimeOffset Ts = new(2026, 6, 3, 20, 15, 0, TimeSpan.FromHours(1));
    private static readonly TrackIdentity Track = TrackIdentity.Create("Teardrop", "Massive Attack", "Mezzanine");

    // ── CreateUserChat ─────────────────────────────────────────────────────────

    [Fact]
    public void CreateUserChat_HappyPath_SetsFields()
    {
        var evt = SessionEvent.CreateUserChat(11, Ts, " Default ", "  something dark  ", Mood.Noir);

        evt.Id.Should().Be(11);
        evt.EventType.Should().BeSameAs(SessionEventType.UserChat);
        evt.Timestamp.Should().Be(Ts);
        evt.UserLabel.Should().Be("me");
        evt.PromptSetName.Should().Be("Default");
        evt.Content.Should().Be("  something dark  ");
        evt.Mood.Should().BeSameAs(Mood.Noir);
        evt.Track.Should().BeNull();
        evt.DurationSeconds.Should().BeNull();
        evt.IsActive.Should().BeTrue();
        evt.ConversationBlock.Should().BeNull();
    }

    [Fact]
    public void CreateUserChat_WithoutMood_KeepsMoodNull()
    {
        SessionEvent.CreateUserChat(1, Ts, "Default", "hi").Mood.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateUserChat_BlankContent_ThrowsDomainException(string? content)
    {
        Action act = () => SessionEvent.CreateUserChat(1, Ts, "Default", content);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateUserChat_BlankPromptSetName_ThrowsDomainException(string? name)
    {
        Action act = () => SessionEvent.CreateUserChat(1, Ts, name, "hi");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateUserChat_CustomUserLabel_IsTrimmed()
    {
        SessionEvent.CreateUserChat(1, Ts, "Default", "hi", userLabel: "  guest ").UserLabel.Should().Be("guest");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateUserChat_BlankUserLabel_DefaultsToMe(string? label)
    {
        SessionEvent.CreateUserChat(1, Ts, "Default", "hi", userLabel: label).UserLabel
            .Should().Be(SessionEvent.DefaultUserLabel).And.Be("me");
    }

    // ── CreateAiReply ──────────────────────────────────────────────────────────

    [Fact]
    public void CreateAiReply_HappyPath_SetsFields()
    {
        var evt = SessionEvent.CreateAiReply(12, Ts, "Jazz", "Try **So What** by **Miles Davis**.");

        evt.Id.Should().Be(12);
        evt.EventType.Should().BeSameAs(SessionEventType.AiReply);
        evt.Timestamp.Should().Be(Ts);
        evt.UserLabel.Should().Be("me");
        evt.PromptSetName.Should().Be("Jazz");
        evt.Content.Should().Be("Try **So What** by **Miles Davis**.");
        evt.Mood.Should().BeNull();
        evt.Track.Should().BeNull();
        evt.DurationSeconds.Should().BeNull();
        evt.IsActive.Should().BeTrue();
        evt.ConversationBlock.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n ")]
    public void CreateAiReply_BlankContent_ThrowsDomainException(string? content)
    {
        Action act = () => SessionEvent.CreateAiReply(1, Ts, "Default", content);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateAiReply_BlankPromptSetName_ThrowsDomainException()
    {
        Action act = () => SessionEvent.CreateAiReply(1, Ts, " ", "reply");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateAiReply_CustomUserLabel_IsUsed()
    {
        SessionEvent.CreateAiReply(1, Ts, "Default", "reply", userLabel: "you").UserLabel.Should().Be("you");
    }

    // ── CreateTrackInteraction ─────────────────────────────────────────────────

    [Theory]
    [InlineData("track-added")]
    [InlineData("track-youtube")]
    public void CreateTrackInteraction_ClientLoggableType_SetsFields(string wire)
    {
        var type = SessionEventType.From(wire);

        var evt = SessionEvent.CreateTrackInteraction(13, type, Ts, "Default", Track, 331.5);

        evt.Id.Should().Be(13);
        evt.EventType.Should().BeSameAs(type);
        evt.Timestamp.Should().Be(Ts);
        evt.UserLabel.Should().Be("me");
        evt.PromptSetName.Should().Be("Default");
        evt.Track.Should().BeSameAs(Track);
        evt.DurationSeconds.Should().Be(331.5);
        evt.Content.Should().BeNull();
        evt.Mood.Should().BeNull();
        evt.IsActive.Should().BeTrue();
        evt.ConversationBlock.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    public void CreateTrackInteraction_NullOrZeroDuration_IsAccepted(double? duration)
    {
        SessionEvent.CreateTrackInteraction(1, SessionEventType.TrackAdded, Ts, "Default", Track, duration)
            .DurationSeconds.Should().Be(duration);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    public void CreateTrackInteraction_NegativeOrNaNDuration_ThrowsDomainException(double duration)
    {
        Action act = () =>
            SessionEvent.CreateTrackInteraction(1, SessionEventType.TrackAdded, Ts, "Default", Track, duration);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("user-chat")]
    [InlineData("ai-reply")]
    [InlineData("track-suggestions")]
    public void CreateTrackInteraction_NonClientLoggableType_ThrowsDomainException(string wire)
    {
        Action act = () =>
            SessionEvent.CreateTrackInteraction(1, SessionEventType.From(wire), Ts, "Default", Track, null);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateTrackInteraction_NullEventType_ThrowsArgumentNullException()
    {
        Action act = () => SessionEvent.CreateTrackInteraction(1, null!, Ts, "Default", Track, null);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CreateTrackInteraction_NullTrack_ThrowsArgumentNullException()
    {
        Action act = () =>
            SessionEvent.CreateTrackInteraction(1, SessionEventType.TrackYouTube, Ts, "Default", null!, null);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CreateTrackInteraction_BlankPromptSetName_ThrowsDomainException()
    {
        Action act = () =>
            SessionEvent.CreateTrackInteraction(1, SessionEventType.TrackAdded, Ts, null, Track, null);

        act.Should().Throw<DomainException>();
    }

    // ── CreateTrackSuggestions ─────────────────────────────────────────────────

    [Fact]
    public void CreateTrackSuggestions_HappyPath_SetsFieldsAndBlock()
    {
        const string json = """[{"title":"Teardrop","artist":"Massive Attack"}]""";

        var evt = SessionEvent.CreateTrackSuggestions(14, Ts, "Default", json, 12);

        evt.Id.Should().Be(14);
        evt.EventType.Should().BeSameAs(SessionEventType.TrackSuggestions);
        evt.Timestamp.Should().Be(Ts);
        evt.UserLabel.Should().Be("me");
        evt.PromptSetName.Should().Be("Default");
        evt.Content.Should().Be(json);
        evt.ConversationBlock.Should().Be(12);
        evt.Track.Should().BeNull();
        evt.DurationSeconds.Should().BeNull();
        evt.Mood.Should().BeNull();
        evt.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateTrackSuggestions_BlankContent_ThrowsDomainException(string? content)
    {
        Action act = () => SessionEvent.CreateTrackSuggestions(1, Ts, "Default", content, 12);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void CreateTrackSuggestions_NonPositiveAiReplyId_ThrowsDomainException(int aiReplyId)
    {
        Action act = () => SessionEvent.CreateTrackSuggestions(1, Ts, "Default", "[]", aiReplyId);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateTrackSuggestions_BlankPromptSetName_ThrowsDomainException()
    {
        Action act = () => SessionEvent.CreateTrackSuggestions(1, Ts, "", "[]", 12);

        act.Should().Throw<DomainException>();
    }

    // ── Mutations ──────────────────────────────────────────────────────────────

    [Fact]
    public void AssignToBlock_PositiveId_SetsConversationBlock()
    {
        var evt = SessionEvent.CreateUserChat(1, Ts, "Default", "hi");

        evt.AssignToBlock(7);

        evt.ConversationBlock.Should().Be(7);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AssignToBlock_NonPositiveId_ThrowsDomainExceptionAndKeepsState(int blockId)
    {
        var evt = SessionEvent.CreateUserChat(1, Ts, "Default", "hi");

        Action act = () => evt.AssignToBlock(blockId);

        act.Should().Throw<DomainException>();
        evt.ConversationBlock.Should().BeNull();
    }

    [Fact]
    public void Deactivate_CalledTwice_IsIdempotent()
    {
        var evt = SessionEvent.CreateAiReply(1, Ts, "Default", "reply");

        evt.Deactivate();
        evt.IsActive.Should().BeFalse();

        Action again = () => evt.Deactivate();

        again.Should().NotThrow();
        evt.IsActive.Should().BeFalse();
    }

    // ── ChatMode (Sub-Issue #69, Epic #65 FR-4) ────────────────────────────────

    public static TheoryData<ChatMode?> ChatModes() => new() { ChatMode.Recommend, ChatMode.Discuss, null };

    [Theory]
    [MemberData(nameof(ChatModes))]
    public void CreateUserChat_CarriesTheGivenChatMode(ChatMode? mode)
    {
        var evt = SessionEvent.CreateUserChat(1, Ts, "Default", "hi", Mood.Noir, "alice", mode);

        evt.ChatMode.Should().BeSameAs(mode);
        evt.Mood.Should().BeSameAs(Mood.Noir);
        evt.UserLabel.Should().Be("alice");
    }

    [Theory]
    [MemberData(nameof(ChatModes))]
    public void CreateAiReply_CarriesTheGivenChatMode(ChatMode? mode)
    {
        var evt = SessionEvent.CreateAiReply(1, Ts, "Default", "reply", "bot", mode);

        evt.ChatMode.Should().BeSameAs(mode);
        evt.UserLabel.Should().Be("bot");
    }

    [Fact]
    public void CreateUserChatAndAiReply_WithoutAMode_KeepChatModeNull()
    {
        SessionEvent.CreateUserChat(1, Ts, "Default", "hi").ChatMode.Should().BeNull();
        SessionEvent.CreateAiReply(2, Ts, "Default", "reply").ChatMode.Should().BeNull();
    }

    [Fact]
    public void TrackAndSuggestionEvents_NeverHaveAChatMode()
    {
        SessionEvent.CreateTrackInteraction(1, SessionEventType.TrackAdded, Ts, "Default", Track, 10)
            .ChatMode.Should().BeNull();
        SessionEvent.CreateTrackInteraction(2, SessionEventType.TrackYouTube, Ts, "Default", Track, null)
            .ChatMode.Should().BeNull();
        SessionEvent.CreateTrackSuggestions(3, Ts, "Default", "[]", 2).ChatMode.Should().BeNull();
    }

    [Fact]
    public void IsEntityOfInt_WithIdentityEquality()
    {
        var a = SessionEvent.CreateUserChat(5, Ts, "Default", "one");
        var b = SessionEvent.CreateAiReply(5, Ts, "Default", "two");

        a.Should().BeAssignableTo<Entity<int>>();
        a.Should().Be(b);
    }
}
