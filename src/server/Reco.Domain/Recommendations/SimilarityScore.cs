using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// A similarity score in the closed range [0, 1].
/// </summary>
public sealed class SimilarityScore : ValueObject
{
    private SimilarityScore(double value)
    {
        Value = value;
    }

    /// <summary>Gets the score 0.0 (no similarity).</summary>
    public static SimilarityScore Zero { get; } = new(0.0);

    /// <summary>Gets the score 1.0 (identical).</summary>
    public static SimilarityScore Full { get; } = new(1.0);

    /// <summary>Gets the score value, between 0 and 1 inclusive.</summary>
    public double Value { get; }

    /// <summary>
    /// Creates a score from a value in [0, 1].
    /// </summary>
    /// <exception cref="DomainException">The value is outside [0, 1], NaN or infinite.</exception>
    public static SimilarityScore From(double value) =>
        value is >= 0.0 and <= 1.0
            ? new SimilarityScore(value)
            : throw new DomainException($"Similarity score must be between 0 and 1, but was {value}.");

    /// <summary>
    /// Returns whether this score is at or above the given threshold.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="threshold"/> is <see langword="null"/>.</exception>
    public bool MeetsThreshold(SimilarityScore threshold)
    {
        ArgumentNullException.ThrowIfNull(threshold);
        return Value >= threshold.Value;
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
