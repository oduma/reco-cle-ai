namespace Reco.Application.SessionHistory.Commands;

/// <summary>The outcome of <see cref="LogTrackEventCommand"/>.</summary>
public enum LogTrackEventResult
{
    /// <summary>The track interaction was stored.</summary>
    Logged,

    /// <summary>The event type is blank, unknown, or not loggable by the client (maps to 400).</summary>
    InvalidEventType,

    /// <summary>The title or artist is blank, or the duration is negative or NaN (maps to 400).</summary>
    InvalidTrack,
}
