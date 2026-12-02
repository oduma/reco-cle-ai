using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;

namespace Reco.Application.SessionHistory.Models;

/// <summary>
/// One conversational bubble restored on page load (Phase 9 history hydration): a user prompt or an
/// AI reply. Read model returned by
/// <see cref="Abstractions.ISessionHistoryRepository.GetSnapshotAsync"/>. Owned by Phase 3B (#3).
/// </summary>
public sealed record SessionHistoryTurn
{
    private SessionHistoryTurn(
        int eventId,
        SessionEventType eventType,
        string text,
        DateTimeOffset timestamp,
        bool hasSuggestions,
        Mood? mood,
        ChatMode mode)
    {
        EventId = eventId;
        EventType = eventType;
        Text = text;
        Timestamp = timestamp;
        HasSuggestions = hasSuggestions;
        Mood = mood;
        Mode = mode;
    }

    /// <summary>Gets the <c>session_events</c> id (the rewind target for AI replies).</summary>
    public int EventId { get; }

    /// <summary>Gets <see cref="SessionEventType.UserChat"/> or <see cref="SessionEventType.AiReply"/>.</summary>
    public SessionEventType EventType { get; }

    /// <summary>Gets the prompt or narrative text.</summary>
    public string Text { get; }

    /// <summary>Gets when the event was recorded.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>Gets whether track suggestions are stored for this turn (drives the rewind button).</summary>
    public bool HasSuggestions { get; }

    /// <summary>Gets the mood of a user turn; <see langword="null"/> for AI replies or when unrecorded.</summary>
    public Mood? Mood { get; }

    /// <summary>
    /// Gets the chat mode of the turn; <see cref="ChatMode.Recommend"/> when unrecorded (legacy rows).
    /// </summary>
    public ChatMode Mode { get; }

    /// <summary>
    /// Creates a turn.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// <paramref name="eventType"/> is neither <see cref="SessionEventType.UserChat"/> nor
    /// <see cref="SessionEventType.AiReply"/> (including <see langword="null"/>).
    /// </exception>
    /// <remarks>A <see langword="null"/> <paramref name="mode"/> becomes <see cref="ChatMode.Recommend"/>.</remarks>
    public static SessionHistoryTurn Create(
        int eventId,
        SessionEventType eventType,
        string text,
        DateTimeOffset timestamp,
        bool hasSuggestions,
        Mood? mood,
        ChatMode? mode = null)
    {
        if (eventType != SessionEventType.UserChat && eventType != SessionEventType.AiReply)
        {
            throw new ArgumentException("A history turn must be a user chat or an AI reply.", nameof(eventType));
        }

        return new SessionHistoryTurn(eventId, eventType, text, timestamp, hasSuggestions, mood, mode ?? ChatMode.Recommend);
    }
}
