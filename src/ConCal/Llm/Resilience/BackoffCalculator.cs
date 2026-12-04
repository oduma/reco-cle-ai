using ConCal.Configuration;

namespace ConCal.Llm.Resilience;

/// <summary>Overflow-safe capped exponential backoff with optional full jitter (Epic #96 FR-7.3).</summary>
internal static class BackoffCalculator
{
    /// <summary>
    /// <c>min(InitialBackoffMs * 2^(retry-1), MaxBackoffMs)</c> for retry <c>k &gt;= 1</c>. The exponent is applied in
    /// <see langword="double"/> (saturating to infinity) and clamped before conversion, so huge retry numbers never overflow.
    /// </summary>
    public static TimeSpan BaseDelay(int retry, LlmRetryOptions o) =>
        TimeSpan.FromMilliseconds(Math.Min(Math.ScaleB(o.InitialBackoffMs, retry - 1), o.MaxBackoffMs));

    /// <summary>
    /// The exact base delay, or full jitter <c>j.NextDouble() * base</c> (always within <c>[0, base]</c>) when
    /// <see cref="LlmRetryOptions.UseJitter"/> is enabled.
    /// </summary>
    public static TimeSpan Delay(int retry, LlmRetryOptions o, IJitterSource j)
    {
        var baseDelay = BaseDelay(retry, o);
        return o.UseJitter ? baseDelay * j.NextDouble() : baseDelay;
    }
}
