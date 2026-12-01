using Reco.Domain.Common;

namespace Reco.Domain.MusicalDiary;

/// <summary>
/// The prompts a user sent on one diary day: the raw material for a diary entry.
/// </summary>
public sealed class DiaryDayActivity : ValueObject
{
    private DiaryDayActivity(DiaryDate date, IReadOnlyList<DiaryPromptRecord> prompts)
    {
        Date = date;
        Prompts = prompts;
    }

    /// <summary>Gets the day.</summary>
    public DiaryDate Date { get; }

    /// <summary>Gets the prompts sent that day, in order.</summary>
    public IReadOnlyList<DiaryPromptRecord> Prompts { get; }

    /// <summary>
    /// Creates a day's activity from a non-empty list of prompts (copied).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="date"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">The prompts are null or empty.</exception>
    public static DiaryDayActivity Create(DiaryDate date, IEnumerable<DiaryPromptRecord>? prompts)
    {
        ArgumentNullException.ThrowIfNull(date);

        DiaryPromptRecord[] copy = [.. prompts ?? []];
        return copy.Length == 0
            ? throw new DomainException($"A diary day needs at least one prompt ({date}).")
            : new DiaryDayActivity(date, Array.AsReadOnly(copy));
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Date;
        foreach (var prompt in Prompts)
        {
            yield return prompt;
        }
    }
}
