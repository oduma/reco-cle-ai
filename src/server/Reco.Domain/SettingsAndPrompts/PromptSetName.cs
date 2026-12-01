using Reco.Domain.Common;

namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// The user-visible name of a prompt set. Equality ignores case.
/// </summary>
public sealed class PromptSetName : ValueObject
{
    private PromptSetName(string value)
    {
        Value = value;
    }

    /// <summary>Gets the name of the built-in "Default" prompt set.</summary>
    public static PromptSetName Default { get; } = new("Default");

    /// <summary>Gets the trimmed name with its original casing.</summary>
    public string Value { get; }

    /// <summary>
    /// Creates a prompt set name, trimming surrounding whitespace.
    /// </summary>
    /// <exception cref="DomainException">The value is null, empty or whitespace.</exception>
    public static PromptSetName Create(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new DomainException("Prompt set name is required.")
            : new PromptSetName(value.Trim());

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value.ToUpperInvariant();
    }
}
