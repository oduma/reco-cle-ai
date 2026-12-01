using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// An artist the user never wants recommended. Equality and matching ignore case.
/// </summary>
public sealed class AvoidedArtist : ValueObject
{
    private AvoidedArtist(string name)
    {
        Name = name;
    }

    /// <summary>Gets the trimmed artist name with its original casing.</summary>
    public string Name { get; }

    /// <summary>
    /// Creates an avoided artist from a name, trimming surrounding whitespace.
    /// </summary>
    /// <exception cref="DomainException">The name is null, empty or whitespace.</exception>
    public static AvoidedArtist Create(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? throw new DomainException("Avoided artist name is required.")
            : new AvoidedArtist(name.Trim());

    /// <summary>
    /// Returns whether the given artist (trimmed) equals this artist, ignoring case.
    /// </summary>
    public bool Matches(string? artist) =>
        string.Equals(artist?.Trim(), Name, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Name.ToUpperInvariant();
    }
}
