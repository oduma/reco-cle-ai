using System.Globalization;

namespace Reco.Infrastructure.Common;

/// <summary>
/// Converts between <see cref="DateTimeOffset"/> and the ISO 8601 TEXT timestamps stored in SQLite.
/// Shared by every slice's EF Core adapters.
/// </summary>
internal static class PersistedTimestamp
{
    /// <summary>Formats <paramref name="value"/> as a round-trip ("O") UTC string, e.g. <c>2026-12-01T10:30:00.0000000Z</c>.</summary>
    public static string Format(DateTimeOffset value) =>
        value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    /// <summary>
    /// Parses a stored timestamp (round-trip, offset or SQLite <c>datetime('now')</c> form; values without an
    /// offset are UTC). Unparsable legacy values map to <see cref="DateTimeOffset.UnixEpoch"/> so old rows still load.
    /// </summary>
    public static DateTimeOffset Parse(string? value) =>
        TryParse(value, out var parsed) ? parsed : DateTimeOffset.UnixEpoch;

    /// <summary>
    /// Parses a stored timestamp like <see cref="Parse"/>, but reports unparsable values instead of mapping them
    /// (the equivalent of SQLite's <c>DATE(timestamp)</c> yielding <c>NULL</c>). The result is normalised to UTC.
    /// </summary>
    public static bool TryParse(string? value, out DateTimeOffset utc)
    {
        var parsed = DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out utc);
        utc = utc.ToUniversalTime();
        return parsed;
    }
}
