using System.Text;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SessionHistory;

/// <summary>
/// Rebuilds the AI conversation history and the temporal session preamble from the active session log
/// of a prompt set (Epic #3 FR-2.1). The preamble text is byte-identical to the legacy
/// <c>SessionContextBuilder</c>. Owned by Phase 3B (#3).
/// </summary>
public sealed class SessionContextAssembler(
    ISessionHistoryRepository repository,
    IAppSettingsReader settings,
    IDateTimeProvider clock)
{
    /// <summary>The assumed track duration, in seconds, when the setting is missing or invalid.</summary>
    public const double DefaultTrackDurationSeconds = 210.0;

    private const int ExcerptLength = 120;

    private static readonly SettingKey DefaultDurationKey =
        SettingKey.Create(AppSettingKeys.SessionDefaultTrackDurationSeconds);

    /// <summary>
    /// Assembles the context of <paramref name="promptSetName"/>. An empty log yields an empty history
    /// and a <see langword="null"/> preamble.
    /// </summary>
    public async Task<SessionContext> AssembleAsync(string promptSetName, CancellationToken cancellationToken = default)
    {
        var events = await repository.GetActiveEventsAsync(promptSetName, cancellationToken);
        if (events.Count == 0)
        {
            return new SessionContext([], null);
        }

        var defaultDuration = await GetDefaultTrackDurationAsync(cancellationToken);
        return new SessionContext(BuildHistory(events), BuildPreamble(events, defaultDuration, clock.UtcNow));
    }

    private async Task<double> GetDefaultTrackDurationAsync(CancellationToken cancellationToken)
    {
        var configured = await settings.GetDoubleAsync(DefaultDurationKey, DefaultTrackDurationSeconds, cancellationToken);
        return double.IsFinite(configured) && configured > 0 ? configured : DefaultTrackDurationSeconds;
    }

    private static List<ConversationMessage> BuildHistory(IReadOnlyList<SessionEvent> events) =>
        events
            .Where(e => e.EventType == SessionEventType.UserChat || e.EventType == SessionEventType.AiReply)
            .Where(e => !string.IsNullOrWhiteSpace(e.Content))
            .Select(e => ConversationMessage.Create(
                e.EventType == SessionEventType.UserChat ? ConversationMessage.UserRole : ConversationMessage.ModelRole,
                e.Content!))
            .ToList();

    private static string BuildPreamble(IReadOnlyList<SessionEvent> events, double defaultTrackDuration, DateTimeOffset now)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"[{now:dddd dd MMMM yyyy, HH:mm} UTC]");
        sb.AppendLine();
        sb.AppendLine("Full session history:");

        foreach (var e in events)
        {
            var t = e.Timestamp.ToString("HH:mm");
            if (e.EventType == SessionEventType.UserChat)
            {
                sb.AppendLine($"- {t} — me: \"{e.Content}\"");
            }
            else if (e.EventType == SessionEventType.AiReply)
            {
                sb.AppendLine($"- {t} — Reasonic: \"{Excerpt(e.Content!)}\"");
            }
            else if (e.EventType == SessionEventType.TrackAdded)
            {
                var album = e.Track!.Album is not null ? $" · {e.Track.Album}" : string.Empty;
                sb.AppendLine($"- {t} — me: added \"{e.Track.Title}\" · {e.Track.Artist}{album}");
            }
            else if (e.EventType == SessionEventType.TrackYouTube)
            {
                sb.AppendLine($"- {t} — me: looked up \"{e.Track!.Title}\" · {e.Track.Artist} on YouTube");
            }
        }

        AppendSinceLastReply(sb, events, defaultTrackDuration, now);

        return sb.ToString().TrimEnd();
    }

    // "Since your last reply" section: only when track interactions followed the last AI reply.
    private static void AppendSinceLastReply(
        StringBuilder sb, IReadOnlyList<SessionEvent> events, double defaultTrackDuration, DateTimeOffset now)
    {
        var lastAiReply = events.LastOrDefault(e => e.EventType == SessionEventType.AiReply);
        if (lastAiReply is null)
        {
            return;
        }

        var tracksSince = events
            .Where(e => e.Timestamp > lastAiReply.Timestamp)
            .Where(e => e.EventType == SessionEventType.TrackAdded || e.EventType == SessionEventType.TrackYouTube)
            .ToList();

        if (tracksSince.Count == 0)
        {
            return;
        }

        sb.AppendLine();
        sb.AppendLine($"Since your last reply ({lastAiReply.Timestamp:HH:mm}):");

        foreach (var e in tracksSince)
        {
            var t = e.Timestamp.ToString("HH:mm");
            sb.AppendLine(e.EventType == SessionEventType.TrackAdded
                ? $"- {t} — me: added \"{e.Track!.Title}\" · {e.Track.Artist}"
                : $"- {t} — me: looked up \"{e.Track!.Title}\" · {e.Track.Artist} on YouTube");
        }

        var totalTrackSec = tracksSince.Sum(e => e.DurationSeconds ?? defaultTrackDuration);
        var elapsedSec = (now - lastAiReply.Timestamp).TotalSeconds;
        var totalMin = (int)Math.Round(totalTrackSec / 60.0);
        var elapsedMin = (int)Math.Round(elapsedSec / 60.0);

        sb.Append($"→ ~{totalMin} min of music. {elapsedMin} min has passed — ");
        sb.AppendLine(totalTrackSec > elapsedSec
            ? "I may still be listening to those tracks."
            : "I have most likely finished listening.");
    }

    private static string Excerpt(string narrative) =>
        narrative.Length > ExcerptLength ? narrative[..ExcerptLength].TrimEnd() + "..." : narrative;
}
