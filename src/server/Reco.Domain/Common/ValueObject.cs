namespace Reco.Domain.Common;

/// <summary>
/// Base type for immutable domain objects defined entirely by their attribute values.
/// </summary>
/// <remarks>
/// Two value objects are equal when they have the same runtime type and their
/// equality components are equal in order. Components may be <see langword="null"/>.
/// </remarks>
public abstract class ValueObject : IEquatable<ValueObject>
{
    /// <summary>
    /// Determines whether two value objects are equal.
    /// </summary>
    public static bool operator ==(ValueObject? left, ValueObject? right) =>
        left is null ? right is null : left.Equals(right);

    /// <summary>
    /// Determines whether two value objects are not equal.
    /// </summary>
    public static bool operator !=(ValueObject? left, ValueObject? right) => !(left == right);

    /// <inheritdoc />
    public bool Equals(ValueObject? other) =>
        other is not null
        && other.GetType() == GetType()
        && GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as ValueObject);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var component in GetEqualityComponents())
        {
            hash.Add(component);
        }

        return hash.ToHashCode();
    }

    /// <summary>
    /// Returns the values that define this object's identity, in a stable order.
    /// </summary>
    protected abstract IEnumerable<object?> GetEqualityComponents();
}
