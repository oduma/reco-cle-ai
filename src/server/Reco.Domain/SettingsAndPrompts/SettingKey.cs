using Reco.Domain.Common;

namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// The key of an application setting. Equality ignores case.
/// </summary>
public sealed class SettingKey : ValueObject
{
    private SettingKey(string value)
    {
        Value = value;
        IsSecret = string.Equals(value, AppSettingKeys.GeminiApiKey, StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, AppSettingKeys.LastFmApiKey, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Gets the trimmed key with its original casing.</summary>
    public string Value { get; }

    /// <summary>Gets a value indicating whether the setting holds a secret (an API key).</summary>
    public bool IsSecret { get; }

    /// <summary>
    /// Creates a setting key, trimming surrounding whitespace.
    /// </summary>
    /// <exception cref="DomainException">The value is null, empty or whitespace.</exception>
    public static SettingKey Create(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new DomainException("Setting key is required.")
            : new SettingKey(value.Trim());

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value.ToUpperInvariant();
    }
}
