using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// A named, user-managed recommendation prompt and whether it keeps its own session memory.
/// </summary>
public sealed class PromptSet : AggregateRoot<int>
{
    private PromptSet(
        int id, PromptSetName name, bool useSession, PromptTemplate template,
        DateTimeOffset createdAt, DateTimeOffset updatedAt)
        : base(id)
    {
        Name = name;
        UseSession = useSession;
        Template = template;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    /// <summary>Gets the prompt set name.</summary>
    public PromptSetName Name { get; private set; }

    /// <summary>Gets a value indicating whether the set keeps an isolated session memory.</summary>
    public bool UseSession { get; private set; }

    /// <summary>Gets the recommendation prompt template.</summary>
    public PromptTemplate Template { get; private set; }

    /// <summary>Gets when the set was created.</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>Gets when the set was last changed.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Creates a prompt set without raising events. <paramref name="updatedAt"/> defaults to <paramref name="createdAt"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="template"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException"><paramref name="updatedAt"/> is earlier than <paramref name="createdAt"/>.</exception>
    public static PromptSet Create(
        int id, PromptSetName name, bool useSession, PromptTemplate template,
        DateTimeOffset createdAt, DateTimeOffset? updatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(template);
        var effectiveUpdatedAt = updatedAt ?? createdAt;
        EnsureNotBefore(effectiveUpdatedAt, createdAt);
        return new PromptSet(id, name, useSession, template, createdAt, effectiveUpdatedAt);
    }

    /// <summary>
    /// Replaces every editable field and raises <see cref="PromptSetUpdatedEvent"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="template"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException"><paramref name="updatedAt"/> is earlier than <see cref="CreatedAt"/>.</exception>
    public void Update(PromptSetName name, bool useSession, PromptTemplate template, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(template);
        EnsureNotBefore(updatedAt, CreatedAt);

        var previousName = Name;
        Name = name;
        UseSession = useSession;
        Template = template;
        UpdatedAt = updatedAt;
        RaiseDomainEvent(new PromptSetUpdatedEvent(Id, previousName, name, useSession, updatedAt));
    }

    /// <summary>
    /// Raises <see cref="PromptSetActivatedEvent"/> without changing state.
    /// </summary>
    public void Activate(DateTimeOffset occurredOn) =>
        RaiseDomainEvent(new PromptSetActivatedEvent(Id, Name, occurredOn));

    private static void EnsureNotBefore(DateTimeOffset updatedAt, DateTimeOffset createdAt)
    {
        if (updatedAt < createdAt)
        {
            throw new DomainException($"Prompt set update time {updatedAt:O} is earlier than its creation time {createdAt:O}.");
        }
    }
}
