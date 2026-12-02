using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// How the AI should treat a chat message: produce new recommendations, or discuss the ones on display.
/// </summary>
public sealed class ChatMode : ValueObject
{
    private ChatMode(string value, bool isDiscuss)
    {
        Value = value;
        IsDiscuss = isDiscuss;
    }

    /// <summary>Gets the recommend mode (the default): the AI suggests new tracks.</summary>
    public static ChatMode Recommend { get; } = new("recommend", isDiscuss: false);

    /// <summary>Gets the discuss mode: the AI talks about the displayed tracks and suggests none.</summary>
    public static ChatMode Discuss { get; } = new("discuss", isDiscuss: true);

    /// <summary>Gets both modes in declaration order.</summary>
    public static IReadOnlyList<ChatMode> All { get; } = [Recommend, Discuss];

    /// <summary>Gets the lowercase wire value.</summary>
    public string Value { get; }

    /// <summary>Gets a value indicating whether this is <see cref="Discuss"/>.</summary>
    public bool IsDiscuss { get; }

    /// <summary>
    /// Resolves a mode by wire value (trimmed, case-insensitive). Null or whitespace yields <see cref="Recommend"/>.
    /// </summary>
    /// <exception cref="DomainException">The value is not a known chat mode.</exception>
    public static ChatMode From(string? value) =>
        TryFrom(value, out var mode) ? mode! : throw new DomainException($"Unknown chat mode '{value}'.");

    /// <summary>
    /// Resolves a mode by wire value (trimmed, case-insensitive) without throwing.
    /// Null or whitespace yields <see cref="Recommend"/>; an unknown value yields <see langword="false"/>.
    /// </summary>
    public static bool TryFrom(string? value, out ChatMode? mode)
    {
        mode = string.IsNullOrWhiteSpace(value)
            ? Recommend
            : All.FirstOrDefault(m => string.Equals(m.Value, value.Trim(), StringComparison.OrdinalIgnoreCase));
        return mode is not null;
    }

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
