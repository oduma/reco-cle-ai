using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// The tone a user asks the AI to answer in. <see cref="Normal"/> means no mood annotation.
/// </summary>
public sealed class Mood : ValueObject
{
    private Mood(string name)
    {
        Name = name;
        IsNormal = name == "normal";
        AnnotationSettingKey = IsNormal ? null : "MOOD_ANNOTATION_" + name.ToUpperInvariant();
    }

    /// <summary>Gets the default mood (no annotation).</summary>
    public static Mood Normal { get; } = new("normal");

    /// <summary>Gets the poetic mood.</summary>
    public static Mood Poetic { get; } = new("poetic");

    /// <summary>Gets the humorous mood.</summary>
    public static Mood Humorous { get; } = new("humorous");

    /// <summary>Gets the cosmic mood.</summary>
    public static Mood Cosmic { get; } = new("cosmic");

    /// <summary>Gets the minimalist mood.</summary>
    public static Mood Minimalist { get; } = new("minimalist");

    /// <summary>Gets the romantic mood.</summary>
    public static Mood Romantic { get; } = new("romantic");

    /// <summary>Gets the chaotic mood.</summary>
    public static Mood Chaotic { get; } = new("chaotic");

    /// <summary>Gets the noir mood.</summary>
    public static Mood Noir { get; } = new("noir");

    /// <summary>Gets the psychedelic mood.</summary>
    public static Mood Psychedelic { get; } = new("psychedelic");

    /// <summary>Gets all nine moods in declaration order.</summary>
    public static IReadOnlyList<Mood> All { get; } =
        [Normal, Poetic, Humorous, Cosmic, Minimalist, Romantic, Chaotic, Noir, Psychedelic];

    /// <summary>Gets the lowercase wire value.</summary>
    public string Name { get; }

    /// <summary>Gets a value indicating whether this is <see cref="Normal"/>.</summary>
    public bool IsNormal { get; }

    /// <summary>Gets the app setting key holding this mood's prompt annotation, or <see langword="null"/> for <see cref="Normal"/>.</summary>
    public string? AnnotationSettingKey { get; }

    /// <summary>
    /// Resolves a mood by name (case-insensitive). Null or whitespace yields <see cref="Normal"/>.
    /// </summary>
    /// <exception cref="DomainException">The name is not a known mood.</exception>
    public static Mood From(string? value) =>
        TryFrom(value, out var mood) ? mood! : throw new DomainException($"Unknown mood '{value}'.");

    /// <summary>
    /// Resolves a mood by name without throwing. Null or whitespace yields <see cref="Normal"/>.
    /// </summary>
    public static bool TryFrom(string? value, out Mood? mood)
    {
        mood = string.IsNullOrWhiteSpace(value)
            ? Normal
            : All.FirstOrDefault(m => string.Equals(m.Name, value, StringComparison.OrdinalIgnoreCase));
        return mood is not null;
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Name;
    }
}
