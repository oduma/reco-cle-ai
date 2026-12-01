using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// The AI voice a recommendation request is routed to.
/// </summary>
public sealed class ProviderPreference : ValueObject
{
    private ProviderPreference(string value, bool isLocal)
    {
        Value = value;
        IsLocal = isLocal;
    }

    /// <summary>Gets the cloud Gemini provider ("Cosmic Voice"); the default.</summary>
    public static ProviderPreference Gemini { get; } = new("gemini", isLocal: false);

    /// <summary>Gets the local Ollama whisper model.</summary>
    public static ProviderPreference InnerWhisper { get; } = new("inner-whisper", isLocal: true);

    /// <summary>Gets the local Ollama shout model.</summary>
    public static ProviderPreference InnerShout { get; } = new("inner-shout", isLocal: true);

    /// <summary>Gets the wire value.</summary>
    public string Value { get; }

    /// <summary>Gets a value indicating whether the provider runs locally.</summary>
    public bool IsLocal { get; }

    /// <summary>
    /// Resolves a provider by wire value (case-insensitive, untrimmed). Anything unrecognised yields <see cref="Gemini"/>.
    /// </summary>
    public static ProviderPreference From(string? value) =>
        string.Equals(value, InnerWhisper.Value, StringComparison.OrdinalIgnoreCase) ? InnerWhisper
        : string.Equals(value, InnerShout.Value, StringComparison.OrdinalIgnoreCase) ? InnerShout
        : Gemini;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
