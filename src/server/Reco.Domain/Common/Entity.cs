using System.Runtime.CompilerServices;

namespace Reco.Domain.Common;

/// <summary>
/// Base type for domain objects defined by identity rather than by attribute values.
/// </summary>
/// <remarks>
/// Two entities are equal when they have the same runtime type and the same non-default
/// identifier. A transient entity (one whose identifier is still the default value) is
/// only equal to itself.
/// </remarks>
/// <typeparam name="TId">The identifier type.</typeparam>
public abstract class Entity<TId>
    where TId : notnull
{
    /// <summary>
    /// Initializes a new entity with the given identifier.
    /// </summary>
    /// <param name="id">The entity identifier.</param>
    protected Entity(TId id)
    {
        Id = id;
    }

    /// <summary>
    /// Initializes a new transient entity whose identifier is the default value.
    /// </summary>
    protected Entity()
    {
        Id = default!;
    }

    /// <summary>
    /// Gets the entity identifier.
    /// </summary>
    public TId Id { get; protected init; }

    private bool IsTransient => EqualityComparer<TId>.Default.Equals(Id, default!);

    /// <summary>
    /// Determines whether two entities are equal.
    /// </summary>
    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        left is null ? right is null : left.Equals(right);

    /// <summary>
    /// Determines whether two entities are not equal.
    /// </summary>
    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !(left == right);

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj is not Entity<TId> other || other.GetType() != GetType())
        {
            return false;
        }

        if (IsTransient || other.IsTransient)
        {
            return false;
        }

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    /// <inheritdoc />
    public override int GetHashCode() =>
        IsTransient ? RuntimeHelpers.GetHashCode(this) : HashCode.Combine(GetType(), Id);
}
