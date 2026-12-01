using Reco.Domain.Common;
using Reco.Domain.SessionHistory;

namespace Reco.Domain.Tests.SessionHistory;

// Contract (Reco.Domain.SessionHistory):
//   public sealed class SessionEventType : ValueObject
//   {
//       public static SessionEventType UserChat         { get; } // Value "user-chat"
//       public static SessionEventType AiReply          { get; } // Value "ai-reply"
//       public static SessionEventType TrackAdded       { get; } // Value "track-added"
//       public static SessionEventType TrackYouTube     { get; } // Value "track-youtube"
//       public static SessionEventType TrackSuggestions { get; } // Value "track-suggestions"
//       public static IReadOnlyList<SessionEventType> All { get; } // the 5 singletons, in the order above
//
//       // Ordinal case-insensitive match on the wire value -> singleton (legacy SessionEventRequest
//       // validates with OrdinalIgnoreCase); null/empty/whitespace/unknown -> DomainException.
//       public static SessionEventType From(string? value);
//
//       public string Value             { get; } // lowercase wire value persisted in session_events.event_type
//       public bool   IsClientLoggable  { get; } // true only for TrackAdded and TrackYouTube
//       public override string ToString();       // returns Value
//   }
//   Equality component: Value.
public class SessionEventTypeTests
{
    public static TheoryData<string, SessionEventType> WireValues => new()
    {
        { "user-chat", SessionEventType.UserChat },
        { "ai-reply", SessionEventType.AiReply },
        { "track-added", SessionEventType.TrackAdded },
        { "track-youtube", SessionEventType.TrackYouTube },
        { "track-suggestions", SessionEventType.TrackSuggestions },
    };

    [Theory]
    [MemberData(nameof(WireValues))]
    public void From_WireValue_RoundTripsToSingleton(string wire, SessionEventType expected)
    {
        var type = SessionEventType.From(wire);

        type.Should().BeSameAs(expected);
        type.Value.Should().Be(wire);
        type.ToString().Should().Be(wire);
    }

    [Theory]
    [InlineData("USER-CHAT")]
    [InlineData("Track-YouTube")]
    public void From_IsCaseInsensitive(string wire)
    {
        SessionEventType.From(wire).Value.Should().Be(wire.ToLowerInvariant());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("track-played")]
    [InlineData("user_chat")]
    public void From_NullBlankOrUnknown_ThrowsDomainException(string? wire)
    {
        Action act = () => SessionEventType.From(wire);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("user-chat", false)]
    [InlineData("ai-reply", false)]
    [InlineData("track-added", true)]
    [InlineData("track-youtube", true)]
    [InlineData("track-suggestions", false)]
    public void IsClientLoggable_TrueOnlyForTrackAddedAndTrackYouTube(string wire, bool expected)
    {
        SessionEventType.From(wire).IsClientLoggable.Should().Be(expected);
    }

    [Fact]
    public void All_ContainsFiveTypesInDeclaredOrder()
    {
        SessionEventType.All.Should().Equal(
            SessionEventType.UserChat,
            SessionEventType.AiReply,
            SessionEventType.TrackAdded,
            SessionEventType.TrackYouTube,
            SessionEventType.TrackSuggestions);
    }

    [Fact]
    public void Equality_SameValue_AreEqual_DifferentValue_AreNotEqual()
    {
        (SessionEventType.From("ai-reply") == SessionEventType.AiReply).Should().BeTrue();
        (SessionEventType.AiReply != SessionEventType.UserChat).Should().BeTrue();
    }
}
