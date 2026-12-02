using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Infrastructure.Common;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.SessionHistory;

/// <summary>
/// EF Core implementation of <see cref="ISessionHistoryRepository"/> over <c>session_events</c> and
/// <c>session_state</c> (Epic #3 FR-3.2). The stored formats are those of the legacy ADO.NET repository:
/// round-trip ("O") UTC timestamps, <c>is_active</c> as 0/1, camelCase <c>{title, artist, album}</c> JSON for
/// <c>track-suggestions</c> and the <c>active_reply_id:&lt;name&gt;</c> state key.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="AddEventAsync"/> flushes to obtain the SQLite autoincrement id; every other mutation is only staged
/// and committed by <see cref="IUnitOfWork"/>. Bulk mutations load the affected rows into the change tracker and
/// then apply their filter to the tracked (current) values, so events staged earlier in the same unit of work are
/// respected. A staged, not yet inserted event that gets deactivated is dropped instead of inserted:
/// <c>is_active</c> has a store default of 1, so EF Core cannot insert it as 0, and an inactive row is invisible
/// to every session query anyway.
/// </para>
/// <para>
/// Reads use committed data only and skip malformed legacy rows (unknown event type, unparsable timestamp,
/// blank required fields, corrupt JSON) instead of throwing.
/// </para>
/// </remarks>
internal sealed class EfSessionHistoryRepository : ISessionHistoryRepository
{
    private const string ActiveReplyKeyPrefix = "active_reply_id:";

    private static readonly string UserChat = SessionEventType.UserChat.Value;
    private static readonly string AiReply = SessionEventType.AiReply.Value;
    private static readonly string TrackSuggestions = SessionEventType.TrackSuggestions.Value;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private readonly AppDbContext _dbContext;
    private readonly IDateTimeProvider _clock;

    public EfSessionHistoryRepository(AppDbContext dbContext, IDateTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(clock);
        _dbContext = dbContext;
        _clock = clock;
    }

    public async Task<int> AddEventAsync(SessionEvent sessionEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionEvent);
        var entity = ToEntity(sessionEvent);
        _dbContext.SessionEvents.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public Task AddSuggestionsAsync(
        int aiReplyId, string promptSetName, IReadOnlyList<TrackIdentity> tracks, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var json = JsonSerializer.Serialize(
            tracks.Select(t => new StoredTrack(t.Title, t.Artist, t.Album)).ToList(), JsonOptions);
        var suggestions = SessionEvent.CreateTrackSuggestions(0, _clock.UtcNow, promptSetName, json, aiReplyId);
        _dbContext.SessionEvents.Add(ToEntity(suggestions));
        return Task.CompletedTask;
    }

    public async Task AssignOpenEventsToBlockAsync(int aiReplyId, string promptSetName, CancellationToken cancellationToken = default)
    {
        var open = await LoadTrackedAsync(
            e => e.IsActive == 1 && e.PromptSetName == promptSetName && e.ConversationBlock == null,
            cancellationToken);
        foreach (var entity in open)
        {
            entity.ConversationBlock = aiReplyId;
        }
    }

    public async Task<IReadOnlyList<SessionEvent>> GetActiveEventsAsync(string promptSetName, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.SessionEvents
            .AsNoTracking()
            .Where(e => e.IsActive == 1 && e.PromptSetName == promptSetName)
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        return rows.Select(ToDomain).OfType<SessionEvent>().ToList();
    }

    public async Task<SessionHistorySnapshot> GetSnapshotAsync(string promptSetName, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.SessionEvents
            .AsNoTracking()
            .Where(e => e.IsActive == 1
                        && e.PromptSetName == promptSetName
                        && (e.EventType == UserChat || e.EventType == AiReply))
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.Id)
            .Select(e => new
            {
                e.Id,
                e.EventType,
                e.Timestamp,
                e.Content,
                e.Mood,
                e.ChatMode,
                HasSuggestions = _dbContext.SessionEvents.Any(s =>
                    s.EventType == TrackSuggestions && s.IsActive == 1 && s.ConversationBlock == e.Id),
            })
            .ToListAsync(cancellationToken);

        var turns = new List<SessionHistoryTurn>(rows.Count);
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Content) || !PersistedTimestamp.TryParse(row.Timestamp, out var timestamp))
            {
                continue;
            }

            turns.Add(SessionHistoryTurn.Create(
                row.Id,
                row.EventType == AiReply ? SessionEventType.AiReply : SessionEventType.UserChat,
                row.Content,
                timestamp,
                row.HasSuggestions,
                ToMood(row.Mood),
                ToChatMode(row.ChatMode)));
        }

        var activeReplies = await GetActiveRepliesAsync(promptSetName, cancellationToken);
        return new SessionHistorySnapshot(turns, await ResolveActiveReplyIdAsync(promptSetName, activeReplies, cancellationToken));
    }

    public async Task<IReadOnlyList<TrackIdentity>?> GetSuggestionsAsync(int aiReplyId, CancellationToken cancellationToken = default)
    {
        var content = await _dbContext.SessionEvents
            .AsNoTracking()
            .Where(e => e.EventType == TrackSuggestions && e.IsActive == 1 && e.ConversationBlock == aiReplyId)
            .OrderBy(e => e.Id)
            .Select(e => e.Content)
            .FirstOrDefaultAsync(cancellationToken);

        return content is null ? null : DeserializeSuggestions(content);
    }

    public async Task<ListeningSession> GetSessionAsync(string promptSetName, CancellationToken cancellationToken = default)
    {
        var activeReplies = await GetActiveRepliesAsync(promptSetName, cancellationToken);
        var activeReplyId = await ResolveActiveReplyIdAsync(promptSetName, activeReplies, cancellationToken);
        return ListeningSession.Restore(promptSetName, activeReplyId, activeReplies.Select(r => r.Id).ToList());
    }

    public async Task SaveActiveReplyAsync(ListeningSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        var key = ActiveReplyKey(session.PromptSetName);

        // FindAsync consults the change tracker first, so saving twice in one unit of work never tracks two rows.
        var entity = await _dbContext.SessionState.FindAsync([key], cancellationToken);

        if (session.ActiveReplyId is not { } replyId)
        {
            if (entity is not null)
            {
                _dbContext.SessionState.Remove(entity);
            }

            return;
        }

        var value = replyId.ToString(CultureInfo.InvariantCulture);
        if (entity is null)
        {
            _dbContext.SessionState.Add(new SessionStateEntity { Key = key, Value = value });
            return;
        }

        entity.Value = value;
        var entry = _dbContext.Entry(entity);
        if (entry.State == EntityState.Deleted)
        {
            // Removed earlier in this unit of work: turn the pending DELETE back into an UPDATE.
            entry.State = EntityState.Modified;
        }
    }

    public async Task DeactivateBlocksAsync(
        string promptSetName, IReadOnlyCollection<int> blockIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(blockIds);
        if (blockIds.Count == 0)
        {
            return;
        }

        List<int?> blocks = [.. blockIds.Select(id => (int?)id)];
        await DeactivateAsync(
            e => e.IsActive == 1 && e.PromptSetName == promptSetName && blocks.Contains(e.ConversationBlock),
            cancellationToken);
    }

    public Task DeactivateAllAsync(string promptSetName, CancellationToken cancellationToken = default) =>
        DeactivateAsync(e => e.IsActive == 1 && e.PromptSetName == promptSetName, cancellationToken);

    private static string ActiveReplyKey(string promptSetName) => ActiveReplyKeyPrefix + promptSetName;

    /// <summary>The set's active AI replies (id and raw stored chat mode), oldest (lowest id) first.</summary>
    private Task<List<ActiveReply>> GetActiveRepliesAsync(string promptSetName, CancellationToken cancellationToken) =>
        _dbContext.SessionEvents
            .AsNoTracking()
            .Where(e => e.IsActive == 1 && e.PromptSetName == promptSetName && e.EventType == AiReply)
            .OrderBy(e => e.Id)
            .Select(e => new ActiveReply(e.Id, e.ChatMode))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// The stored <c>active_reply_id:&lt;name&gt;</c> when it is one of the set's active AI replies; otherwise the
    /// newest active AI reply that is not a discuss turn (legacy NULL, blank or unknown modes count as recommend);
    /// <see langword="null"/> when there is none, so hydration never points at a reply without suggestions.
    /// </summary>
    private async Task<int?> ResolveActiveReplyIdAsync(
        string promptSetName, List<ActiveReply> activeRepliesAscending, CancellationToken cancellationToken)
    {
        var key = ActiveReplyKey(promptSetName);
        var stored = await _dbContext.SessionState
            .AsNoTracking()
            .Where(s => s.Key == key)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (int.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out var storedId)
            && activeRepliesAscending.Exists(r => r.Id == storedId))
        {
            return storedId;
        }

        // Matched in memory on the small projected list: case-insensitive and tolerant of legacy values.
        return activeRepliesAscending.LastOrDefault(r => ToChatMode(r.ChatMode)?.IsDiscuss != true)?.Id;
    }

    private async Task DeactivateAsync(Expression<Func<SessionEventEntity, bool>> predicate, CancellationToken cancellationToken)
    {
        foreach (var entity in await LoadTrackedAsync(predicate, cancellationToken))
        {
            var entry = _dbContext.Entry(entity);
            if (entry.State == EntityState.Added)
            {
                entry.State = EntityState.Detached;
            }
            else
            {
                entity.IsActive = 0;
            }
        }
    }

    /// <summary>
    /// Loads the rows matching <paramref name="predicate"/> into the change tracker, then evaluates it against the
    /// tracked current values (including entities added or modified earlier in this unit of work).
    /// </summary>
    private async Task<List<SessionEventEntity>> LoadTrackedAsync(
        Expression<Func<SessionEventEntity, bool>> predicate, CancellationToken cancellationToken)
    {
        await _dbContext.SessionEvents.Where(predicate).LoadAsync(cancellationToken);
        return _dbContext.SessionEvents.Local.Where(predicate.Compile()).ToList();
    }

    private static SessionEventEntity ToEntity(SessionEvent sessionEvent) => new()
    {
        EventType = sessionEvent.EventType.Value,
        Timestamp = PersistedTimestamp.Format(sessionEvent.Timestamp),
        UserLabel = sessionEvent.UserLabel,
        Content = sessionEvent.Content,
        Artist = sessionEvent.Track?.Artist,
        Album = sessionEvent.Track?.Album,
        Title = sessionEvent.Track?.Title,
        DurationSeconds = sessionEvent.DurationSeconds,
        ConversationBlock = sessionEvent.ConversationBlock,
        Mood = sessionEvent.Mood?.Name,
        PromptSetName = sessionEvent.PromptSetName,
        ChatMode = sessionEvent.ChatMode?.Value,
    };

    /// <summary>Rehydrates a stored row, or returns <see langword="null"/> for a malformed legacy row.</summary>
    private static SessionEvent? ToDomain(SessionEventEntity row)
    {
        var eventType = SessionEventType.All.FirstOrDefault(
            t => string.Equals(t.Value, row.EventType, StringComparison.OrdinalIgnoreCase));
        if (eventType is null || !PersistedTimestamp.TryParse(row.Timestamp, out var timestamp))
        {
            return null;
        }

        try
        {
            var sessionEvent = Create(eventType, row, timestamp);
            if (row.ConversationBlock is int block and > 0)
            {
                sessionEvent.AssignToBlock(block);
            }

            return sessionEvent;
        }
        catch (DomainException)
        {
            // Blank content/artist/title/prompt set, negative duration or a suggestions row without a block.
            return null;
        }
    }

    private static SessionEvent Create(SessionEventType eventType, SessionEventEntity row, DateTimeOffset timestamp)
    {
        if (eventType == SessionEventType.UserChat)
        {
            return SessionEvent.CreateUserChat(
                row.Id, timestamp, row.PromptSetName, row.Content, ToMood(row.Mood), row.UserLabel, ToChatMode(row.ChatMode));
        }

        if (eventType == SessionEventType.AiReply)
        {
            return SessionEvent.CreateAiReply(
                row.Id, timestamp, row.PromptSetName, row.Content, row.UserLabel, ToChatMode(row.ChatMode));
        }

        if (eventType == SessionEventType.TrackSuggestions)
        {
            return SessionEvent.CreateTrackSuggestions(
                row.Id, timestamp, row.PromptSetName, row.Content, row.ConversationBlock ?? 0, row.UserLabel);
        }

        return SessionEvent.CreateTrackInteraction(
            row.Id, eventType, timestamp, row.PromptSetName,
            TrackIdentity.Create(row.Title, row.Artist, row.Album), row.DurationSeconds, row.UserLabel);
    }

    /// <summary>Null, blank and unknown (legacy) moods map to <see langword="null"/>; never throws.</summary>
    private static Mood? ToMood(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Mood.TryFrom(value, out var mood) ? mood : null;

    /// <summary>
    /// "recommend" / "discuss" (trimmed, case-insensitive) map to their mode; null, blank and unknown (legacy) values
    /// map to <see langword="null"/>. Never throws.
    /// </summary>
    private static ChatMode? ToChatMode(string? value) =>
        !string.IsNullOrWhiteSpace(value) && ChatMode.TryFrom(value, out var mode) ? mode : null;

    /// <summary>Parses stored suggestions, dropping items without a title or artist; corrupt JSON yields null.</summary>
    private static List<TrackIdentity>? DeserializeSuggestions(string content)
    {
        List<StoredTrack?>? stored;
        try
        {
            stored = JsonSerializer.Deserialize<List<StoredTrack?>>(content, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        return stored?
            .Where(t => t is not null && !string.IsNullOrWhiteSpace(t.Title) && !string.IsNullOrWhiteSpace(t.Artist))
            .Select(t => TrackIdentity.Create(t!.Title, t.Artist, t.Album))
            .ToList();
    }

    /// <summary>An active AI reply id with its raw stored <c>chat_mode</c>.</summary>
    private sealed record ActiveReply(int Id, string? ChatMode);

    /// <summary>The persisted suggestion item; serialized as camelCase <c>{"title","artist","album"}</c>.</summary>
    private sealed record StoredTrack(string? Title, string? Artist, string? Album);
}
