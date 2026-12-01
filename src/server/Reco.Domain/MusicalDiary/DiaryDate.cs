using System.Globalization;
using Reco.Domain.Common;

namespace Reco.Domain.MusicalDiary;

/// <summary>
/// A calendar day in the Musical Diary, exchanged as an ISO "yyyy-MM-dd" string.
/// </summary>
public sealed class DiaryDate : ValueObject
{
    private const string Format = "yyyy-MM-dd";

    private DiaryDate(DateOnly date)
    {
        Date = date;
        Value = date.ToString(Format, CultureInfo.InvariantCulture);
    }

    /// <summary>Gets the calendar date.</summary>
    public DateOnly Date { get; }

    /// <summary>Gets the date formatted as "yyyy-MM-dd" (invariant culture).</summary>
    public string Value { get; }

    /// <summary>Creates a diary date from a <see cref="DateOnly"/>.</summary>
    public static DiaryDate From(DateOnly date) => new(date);

    /// <summary>
    /// Parses a strict "yyyy-MM-dd" string.
    /// </summary>
    /// <exception cref="DomainException">The value is null, empty or malformed.</exception>
    public static DiaryDate Parse(string? value) =>
        TryParse(value, out var date) ? date! : throw new DomainException($"Invalid diary date '{value}'. Expected yyyy-MM-dd.");

    /// <summary>
    /// Parses a strict "yyyy-MM-dd" string without throwing.
    /// </summary>
    public static bool TryParse(string? value, out DiaryDate? date)
    {
        date = DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? new DiaryDate(parsed)
            : null;
        return date is not null;
    }

    /// <summary>Returns whether this date is strictly before <paramref name="utcToday"/>.</summary>
    public bool IsPastDate(DateOnly utcToday) => Date < utcToday;

    /// <summary>
    /// Ensures this date is strictly before <paramref name="utcToday"/>.
    /// </summary>
    /// <exception cref="DomainException">The date is today or in the future.</exception>
    public void EnsureIsPastDate(DateOnly utcToday)
    {
        if (!IsPastDate(utcToday))
        {
            throw new DomainException($"Diary entries can only be generated for past dates, but {Value} is not before {DiaryDate.From(utcToday)}.");
        }
    }

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Date;
    }
}
