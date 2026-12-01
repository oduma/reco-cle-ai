using Reco.Application.SessionHistory.Models;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;

namespace Reco.Application.SessionHistory.Abstractions;

/// <summary>
/// Persistence port for the per-prompt-set conversation memory (<c>session_events</c> and
/// <c>session_state</c>). Implemented and consumed by Phase 3B (#3).
/// </summary>
/// <remarks>
/// <para>
/// Prompt set names are plain strings here, matching <see cref="ListeningSession.PromptSetName"/> and
/// <see cref="SessionEvent.PromptSetName"/>, so SessionHistory does not depend on SettingsAndPrompts.
/// </para>
/// <para>
/// The persisted, never-evicted no-repeat history lives in the separate
/// <see cref="Recommendations.Abstractions.IRecommendationHistoryRepository"/> (ISP): it survives memory busts.
/// </para>
/// </remarks>
public interface ISessionHistoryRepository
{
    /// <summary>
    /// Inserts a transient <see cref="SessionEvent"/> (created with id <c>0</c>; user chat, AI reply or
    /// client-logged track interaction) and returns the store-generated id. The implementation flushes
    /// to obtain the id, because an AI reply id immediately keys its conversation block and suggestions.
    /// Phase 3B (#3).
    /// </summary>
    Task<int> AddEventAsync(SessionEvent sessionEvent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the tracks suggested by AI reply <paramref name="aiReplyId"/> as a
    /// <see cref="SessionEventType.TrackSuggestions"/> event in that reply's block. The serialization
    /// format is an Infrastructure concern. Phase 3B (#3).
    /// </summary>
    Task AddSuggestionsAsync(
        int aiReplyId, string promptSetName, IReadOnlyList<TrackIdentity> tracks, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns every active event of <paramref name="promptSetName"/> that has no conversation block yet
    /// to block <paramref name="aiReplyId"/> (closes the block once the AI reply is stored). Phase 3B (#3).
    /// </summary>
    Task AssignOpenEventsToBlockAsync(int aiReplyId, string promptSetName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the active events of <paramref name="promptSetName"/> ordered by timestamp, then id;
    /// the input for rebuilding AI conversation context. Phase 3B (#3).
    /// </summary>
    Task<IReadOnlyList<SessionEvent>> GetActiveEventsAsync(string promptSetName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the active user and AI turns of <paramref name="promptSetName"/> with their suggestion
    /// flags, plus the active reply id, for page-load hydration. Phase 3B (#3).
    /// </summary>
    Task<SessionHistorySnapshot> GetSnapshotAsync(string promptSetName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the tracks stored for AI reply <paramref name="aiReplyId"/> (rewind), or
    /// <see langword="null"/> when that reply has no suggestions. Phase 3B (#3).
    /// </summary>
    Task<IReadOnlyList<TrackIdentity>?> GetSuggestionsAsync(int aiReplyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Rehydrates the <see cref="ListeningSession"/> of <paramref name="promptSetName"/>: its active reply id
    /// and its active conversation block ids, oldest first. Never <see langword="null"/>: a prompt set
    /// without history yields an empty session. Phase 3B (#3).
    /// </summary>
    Task<ListeningSession> GetSessionAsync(string promptSetName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists <see cref="ListeningSession.ActiveReplyId"/> of <paramref name="session"/>
    /// (<c>active_reply_id:&lt;name&gt;</c> in <c>session_state</c>; <see langword="null"/> clears it). Phase 3B (#3).
    /// </summary>
    Task SaveActiveReplyAsync(ListeningSession session, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes every event of the given conversation blocks of <paramref name="promptSetName"/>
    /// (FIFO eviction of the ids from <see cref="ListeningSession.ComputeBlocksToEvict"/>). Phase 3B (#3).
    /// </summary>
    Task DeactivateBlocksAsync(
        string promptSetName, IReadOnlyCollection<int> blockIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes every active event of <paramref name="promptSetName"/>, including events not yet
    /// assigned to a block (memory bust, after <see cref="ListeningSession.Bust"/>). Phase 3B (#3).
    /// </summary>
    Task DeactivateAllAsync(string promptSetName, CancellationToken cancellationToken = default);
}
