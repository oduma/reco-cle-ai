using System.Globalization;

namespace ConCal.Llm.Resilience;

/// <summary>Parses <c>Retry-After</c> (delta-seconds or RFC 1123 HTTP-date) into a clamped delay (Epic #96 FR-7.4).</summary>
internal static class RetryAfterParser
{
    /// <summary>Returns the delay clamped to <c>[0, maxBackoffMs]</c>, or <see langword="null"/> when absent or invalid.</summary>
    /// <param name="raw">The raw header value: non-negative integer seconds, or an RFC 1123 date.</param>
    /// <param name="now">The current time, used to turn an HTTP-date into a delay.</param>
    /// <param name="maxBackoffMs">The upper bound of the returned delay, in milliseconds.</param>
    public static TimeSpan? Parse(string? raw, DateTimeOffset now, int maxBackoffMs)
    {
        TimeSpan delay;
        if (int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            delay = TimeSpan.FromSeconds(seconds);
        }
        else if (DateTimeOffset.TryParseExact(
            raw, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
        {
            delay = date - now;
        }
        else
        {
            return null;
        }

        var max = TimeSpan.FromMilliseconds(maxBackoffMs);
        return delay < TimeSpan.Zero ? TimeSpan.Zero : delay > max ? max : delay;
    }
}
