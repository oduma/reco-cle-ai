using Reco.Domain.Common;

namespace Reco.Domain.SessionHistory;

/// <summary>
/// The kind of entry recorded in the session log.
/// </summary>
public sealed class SessionEventType : ValueObject
{
    private SessionEventType(string value, bool isClientLoggable)
    {
        Value = value;
        IsClientLoggable = isClientLoggable;
    }

    /// <summary>Gets the user prompt type.</summary>
    public static SessionEventType UserChat { get; } = new("user-chat", isClientLoggable: false);

    /// <summary>Gets the AI reply type.</summary>
    public static SessionEventType AiReply { get; } = new("ai-reply", isClientLoggable: false);

    /// <summary>Gets the "track added to Clementine" interaction type.</summary>
    public static SessionEventType TrackAdded { get; } = new("track-added", isClientLoggable: true);

    /// <summary>Gets the "track opened on YouTube" interaction type.</summary>
    public static SessionEventType TrackYouTube { get; } = new("track-youtube", isClientLoggable: true);

    /// <summary>Gets the suggested-tracks snapshot type.</summary>
    public static SessionEventType TrackSuggestions { get; } = new("track-suggestions", isClientLoggable: false);

    /// <summary>Gets all event types in declaration order.</summary>
    public static IReadOnlyList<SessionEventType> All { get; } =
        [UserChat, AiReply, TrackAdded, TrackYouTube, TrackSuggestions];

    /// <summary>Gets the lowercase wire value.</summary>
    public string Value { get; }

    /// <summary>Gets a value indicating whether the client may log this type directly.</summary>
    public bool IsClientLoggable { get; }

    /// <summary>
    /// Resolves an event type by wire value (ordinal, case-insensitive).
    /// </summary>
    /// <exception cref="DomainException">The value is blank or unknown.</exception>
    public static SessionEventType From(string? value) =>
        All.FirstOrDefault(t => string.Equals(t.Value, value, StringComparison.OrdinalIgnoreCase))
        ?? throw new DomainException($"Unknown session event type '{value}'.");

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
