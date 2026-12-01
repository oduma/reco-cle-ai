using Reco.Application.Common.Abstractions;

namespace Reco.Application.SessionHistory.Commands;

/// <summary>
/// Logs a client-side track interaction (Clementine add or YouTube lookup) to the active prompt set's
/// session (Epic #3 FR-2.2). Invalid client input yields a rejected <see cref="LogTrackEventResult"/>;
/// the handler never throws for it.
/// </summary>
/// <param name="EventType">The wire event type; only <c>track-added</c> and <c>track-youtube</c> are accepted (ignoring case).</param>
/// <param name="Title">The track title (required).</param>
/// <param name="Artist">The artist (required).</param>
/// <param name="Album">The album, or <see langword="null"/>.</param>
/// <param name="DurationSeconds">The listened duration in seconds (non-negative), or <see langword="null"/>.</param>
/// <param name="Timestamp">When the interaction happened; <see langword="null"/> uses the current UTC time.</param>
public sealed record LogTrackEventCommand(
    string? EventType,
    string? Title,
    string? Artist,
    string? Album,
    double? DurationSeconds,
    DateTimeOffset? Timestamp) : ICommand<LogTrackEventResult>;
