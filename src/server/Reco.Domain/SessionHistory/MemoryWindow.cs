using Reco.Domain.Common;

namespace Reco.Domain.SessionHistory;

/// <summary>
/// How much of the session memory capacity is used by active AI replies.
/// </summary>
public sealed class MemoryWindow : ValueObject
{
    private MemoryWindow(int used, int capacity)
    {
        Used = used;
        Capacity = capacity;
    }

    /// <summary>Gets the number of active AI replies.</summary>
    public int Used { get; }

    /// <summary>Gets the maximum number of AI replies kept in memory.</summary>
    public int Capacity { get; }

    /// <summary>Gets <see cref="Used"/> divided by <see cref="Capacity"/>, or 0 when the capacity is 0.</summary>
    public double FillRatio => Capacity > 0 ? (double)Used / Capacity : 0.0;

    /// <summary>Gets a value indicating whether more replies are used than the capacity allows.</summary>
    public bool RequiresEviction => Used > Capacity;

    /// <summary>Gets how many replies exceed the capacity.</summary>
    public int ExcessCount => Math.Max(0, Used - Capacity);

    /// <summary>
    /// Creates a memory window.
    /// </summary>
    /// <exception cref="DomainException">Either value is negative.</exception>
    public static MemoryWindow Create(int used, int capacity) =>
        used < 0 || capacity < 0
            ? throw new DomainException($"Memory window values must be non-negative (used {used}, capacity {capacity}).")
            : new MemoryWindow(used, capacity);

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Used;
        yield return Capacity;
    }
}
