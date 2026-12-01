using System.Globalization;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// A user-editable recommendation prompt, possibly containing <c>{minTracks}</c> and <c>{maxTracks}</c> tokens.
/// </summary>
public sealed class PromptTemplate : ValueObject
{
    private const string MinTracksToken = "{minTracks}";
    private const string MaxTracksToken = "{maxTracks}";

    private PromptTemplate(string text)
    {
        Text = text;
    }

    /// <summary>Gets the verbatim template text.</summary>
    public string Text { get; }

    /// <summary>
    /// Creates a template. Empty and whitespace text is allowed and kept verbatim.
    /// </summary>
    /// <exception cref="DomainException"><paramref name="text"/> is <see langword="null"/>.</exception>
    public static PromptTemplate Create(string? text) =>
        text is null ? throw new DomainException("Prompt template text is required.") : new PromptTemplate(text);

    /// <summary>
    /// Substitutes the track-count tokens in the template and in the appendix, then appends the appendix.
    /// </summary>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public string BuildSystemInstruction(TrackCountRange trackRange, string responseFormatAppendix)
    {
        ArgumentNullException.ThrowIfNull(trackRange);
        ArgumentNullException.ThrowIfNull(responseFormatAppendix);

        var min = trackRange.MinTracks.ToString(CultureInfo.InvariantCulture);
        var max = trackRange.MaxTracks.ToString(CultureInfo.InvariantCulture);

        return SubstituteTokens(Text, min, max) + SubstituteTokens(responseFormatAppendix, min, max);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Text;
    }

    private static string SubstituteTokens(string text, string min, string max) =>
        text.Replace(MinTracksToken, min, StringComparison.Ordinal)
            .Replace(MaxTracksToken, max, StringComparison.Ordinal);
}
