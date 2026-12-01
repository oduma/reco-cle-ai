using Reco.Domain.Common;
using Reco.Domain.SessionHistory.Events;

namespace Reco.Domain.SessionHistory;

/// <summary>
/// The conversation memory of one prompt set: its active conversation blocks and the reply
/// whose suggestions are currently shown.
/// </summary>
public sealed class ListeningSession : AggregateRoot<string>
{
    private readonly List<int> _activeBlockIds;

    private ListeningSession(string promptSetName, int? activeReplyId, List<int> activeBlockIds)
        : base(promptSetName)
    {
        ActiveReplyId = activeReplyId;
        _activeBlockIds = activeBlockIds;
    }

    /// <summary>Gets the prompt set name (same as <see cref="Entity{TId}.Id"/>).</summary>
    public string PromptSetName => Id;

    /// <summary>Gets the AI reply whose suggestions are active, if any.</summary>
    public int? ActiveReplyId { get; private set; }

    /// <summary>Gets the active conversation block ids, oldest first.</summary>
    public IReadOnlyList<int> ActiveBlockIds => _activeBlockIds.AsReadOnly();

    /// <summary>
    /// Creates an empty session.
    /// </summary>
    /// <exception cref="DomainException">The prompt set name is blank.</exception>
    public static ListeningSession Create(string? promptSetName) =>
        new(RequireName(promptSetName), null, []);

    /// <summary>
    /// Rehydrates a persisted session without raising events.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="activeBlockIds"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">The name is blank, or a reply or block id is not positive.</exception>
    public static ListeningSession Restore(string? promptSetName, int? activeReplyId, IEnumerable<int> activeBlockIds)
    {
        var name = RequireName(promptSetName);
        ArgumentNullException.ThrowIfNull(activeBlockIds);

        if (activeReplyId is { } replyId)
        {
            RequirePositive(replyId, "Active reply id");
        }

        List<int> blocks = [];
        foreach (var blockId in activeBlockIds)
        {
            blocks.Add(RequirePositive(blockId, "Conversation block id"));
        }

        return new ListeningSession(name, activeReplyId, blocks);
    }

    /// <summary>
    /// Appends a conversation block.
    /// </summary>
    /// <exception cref="DomainException"><paramref name="blockId"/> is not positive.</exception>
    public void AddBlock(int blockId) => _activeBlockIds.Add(RequirePositive(blockId, "Conversation block id"));

    /// <summary>
    /// Returns the oldest blocks that exceed the capacity, oldest first, without mutating the session.
    /// </summary>
    /// <exception cref="DomainException"><paramref name="capacity"/> is negative.</exception>
    public IReadOnlyList<int> ComputeBlocksToEvict(int capacity)
    {
        if (capacity < 0)
        {
            throw new DomainException($"Memory capacity must be non-negative, but was {capacity}.");
        }

        return [.. _activeBlockIds.Take(Math.Max(0, _activeBlockIds.Count - capacity))];
    }

    /// <summary>
    /// Sets the active reply, raising <see cref="ActiveReplyChangedEvent"/> when it changes.
    /// </summary>
    /// <exception cref="DomainException"><paramref name="replyId"/> is not positive.</exception>
    public void SetActiveReply(int? replyId, DateTimeOffset occurredOn)
    {
        if (replyId is { } id)
        {
            RequirePositive(id, "Active reply id");
        }

        if (replyId == ActiveReplyId)
        {
            return;
        }

        var previous = ActiveReplyId;
        ActiveReplyId = replyId;
        RaiseDomainEvent(new ActiveReplyChangedEvent(PromptSetName, previous, replyId, occurredOn));
    }

    /// <summary>
    /// Clears the session memory and raises <see cref="SessionMemoryBustedEvent"/>.
    /// </summary>
    public void Bust(DateTimeOffset occurredOn)
    {
        ActiveReplyId = null;
        _activeBlockIds.Clear();
        RaiseDomainEvent(new SessionMemoryBustedEvent(PromptSetName, occurredOn));
    }

    private static string RequireName(string? promptSetName) =>
        string.IsNullOrWhiteSpace(promptSetName)
            ? throw new DomainException("Prompt set name is required.")
            : promptSetName.Trim();

    private static int RequirePositive(int value, string what) =>
        value > 0 ? value : throw new DomainException($"{what} must be positive, but was {value}.");
}
