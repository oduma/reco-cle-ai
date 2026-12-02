using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.SessionHistory;

/// <summary>
/// One entry in the conversation log: a prompt, a reply, a track interaction or a suggestions snapshot.
/// </summary>
public sealed class SessionEvent : Entity<int>
{
    /// <summary>The user label recorded when none is given.</summary>
    public const string DefaultUserLabel = "me";

    private SessionEvent(
        int id,
        SessionEventType eventType,
        DateTimeOffset timestamp,
        string? promptSetName,
        string? userLabel,
        string? content = null,
        TrackIdentity? track = null,
        double? durationSeconds = null,
        int? conversationBlock = null,
        Mood? mood = null,
        ChatMode? chatMode = null)
        : base(id)
    {
        EventType = eventType;
        Timestamp = timestamp;
        PromptSetName = RequirePromptSetName(promptSetName);
        UserLabel = string.IsNullOrWhiteSpace(userLabel) ? DefaultUserLabel : userLabel.Trim();
        Content = content;
        Track = track;
        DurationSeconds = durationSeconds;
        ConversationBlock = conversationBlock;
        Mood = mood;
        ChatMode = chatMode;
        IsActive = true;
    }

    /// <summary>Gets the event type.</summary>
    public SessionEventType EventType { get; }

    /// <summary>Gets when the event happened.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>Gets the user label.</summary>
    public string UserLabel { get; }

    /// <summary>Gets the prompt set the event belongs to.</summary>
    public string PromptSetName { get; }

    /// <summary>Gets the verbatim text content, or <see langword="null"/> for track interactions.</summary>
    public string? Content { get; }

    /// <summary>Gets the track, for track interactions only.</summary>
    public TrackIdentity? Track { get; }

    /// <summary>Gets the listened duration in seconds, for track interactions only.</summary>
    public double? DurationSeconds { get; }

    /// <summary>Gets a value indicating whether the event is still within session memory.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Gets the conversation block (AI reply id) this event belongs to.</summary>
    public int? ConversationBlock { get; private set; }

    /// <summary>Gets the mood of a user chat, if any.</summary>
    public Mood? Mood { get; }

    /// <summary>
    /// Gets the chat mode of a user chat or AI reply; <see langword="null"/> for track and suggestion events and
    /// when unrecorded (legacy rows).
    /// </summary>
    public ChatMode? ChatMode { get; }

    /// <summary>
    /// Creates a user prompt event.
    /// </summary>
    /// <exception cref="DomainException">The prompt set name or content is blank.</exception>
    public static SessionEvent CreateUserChat(
        int id,
        DateTimeOffset timestamp,
        string? promptSetName,
        string? content,
        Mood? mood = null,
        string? userLabel = null,
        ChatMode? chatMode = null) =>
        new(id, SessionEventType.UserChat, timestamp, promptSetName, userLabel,
            content: RequireContent(content), mood: mood, chatMode: chatMode);

    /// <summary>
    /// Creates an AI reply event.
    /// </summary>
    /// <exception cref="DomainException">The prompt set name or content is blank.</exception>
    public static SessionEvent CreateAiReply(
        int id,
        DateTimeOffset timestamp,
        string? promptSetName,
        string? content,
        string? userLabel = null,
        ChatMode? chatMode = null) =>
        new(id, SessionEventType.AiReply, timestamp, promptSetName, userLabel,
            content: RequireContent(content), chatMode: chatMode);

    /// <summary>
    /// Creates a client-logged track interaction event.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="eventType"/> or <paramref name="track"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">The type is not client-loggable, the duration is negative or NaN, or the prompt set name is blank.</exception>
    public static SessionEvent CreateTrackInteraction(
        int id,
        SessionEventType eventType,
        DateTimeOffset timestamp,
        string? promptSetName,
        TrackIdentity track,
        double? durationSeconds,
        string? userLabel = null)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(track);

        if (!eventType.IsClientLoggable)
        {
            throw new DomainException($"Session event type '{eventType}' is not a track interaction.");
        }

        if (durationSeconds is { } duration && !(duration >= 0))
        {
            throw new DomainException($"Track duration must be non-negative, but was {duration}.");
        }

        return new SessionEvent(id, eventType, timestamp, promptSetName, userLabel,
            track: track, durationSeconds: durationSeconds);
    }

    /// <summary>
    /// Creates a suggested-tracks snapshot tied to the AI reply that produced it.
    /// </summary>
    /// <exception cref="DomainException">The content or prompt set name is blank, or the reply id is not positive.</exception>
    public static SessionEvent CreateTrackSuggestions(
        int id,
        DateTimeOffset timestamp,
        string? promptSetName,
        string? content,
        int aiReplyId,
        string? userLabel = null) =>
        new(id, SessionEventType.TrackSuggestions, timestamp, promptSetName, userLabel,
            content: RequireContent(content), conversationBlock: RequirePositive(aiReplyId, "AI reply id"));

    /// <summary>
    /// Assigns this event to a conversation block.
    /// </summary>
    /// <exception cref="DomainException"><paramref name="blockId"/> is not positive.</exception>
    public void AssignToBlock(int blockId) => ConversationBlock = RequirePositive(blockId, "Conversation block id");

    /// <summary>
    /// Removes this event from session memory. Idempotent.
    /// </summary>
    public void Deactivate() => IsActive = false;

    private static string RequirePromptSetName(string? promptSetName) =>
        string.IsNullOrWhiteSpace(promptSetName)
            ? throw new DomainException("Prompt set name is required.")
            : promptSetName.Trim();

    private static string RequireContent(string? content) =>
        string.IsNullOrWhiteSpace(content) ? throw new DomainException("Session event content is required.") : content;

    private static int RequirePositive(int value, string what) =>
        value > 0 ? value : throw new DomainException($"{what} must be positive, but was {value}.");
}
