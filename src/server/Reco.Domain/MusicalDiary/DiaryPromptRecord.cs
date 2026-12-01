using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.MusicalDiary;

/// <summary>
/// A prompt the user sent on a diary day, with the mood it was sent in.
/// </summary>
public sealed class DiaryPromptRecord : ValueObject
{
    private DiaryPromptRecord(string prompt, Mood mood, DateTimeOffset timestamp)
    {
        Prompt = prompt;
        Mood = mood;
        Timestamp = timestamp;
    }

    /// <summary>Gets the trimmed prompt text.</summary>
    public string Prompt { get; }

    /// <summary>Gets the mood the prompt was sent in.</summary>
    public Mood Mood { get; }

    /// <summary>Gets when the prompt was sent.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>
    /// Creates a prompt record.
    /// </summary>
    /// <exception cref="DomainException">The prompt is blank or the mood is <see langword="null"/>.</exception>
    public static DiaryPromptRecord Create(string? prompt, Mood? mood, DateTimeOffset timestamp)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new DomainException("Diary prompt text is required.");
        }

        return mood is null
            ? throw new DomainException("Diary prompt mood is required.")
            : new DiaryPromptRecord(prompt.Trim(), mood, timestamp);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Prompt;
        yield return Mood;
        yield return Timestamp;
    }
}
