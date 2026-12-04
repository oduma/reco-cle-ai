namespace ConCal.Observability;

/// <summary>Parses <c>Logging.MinimumLevel</c> text into a <see cref="ConCalLogLevel"/> (case-insensitive, trimmed).</summary>
internal static class ConCalLogLevelParser
{
    public static ConCalLogLevel Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value.Trim().ToLowerInvariant() switch
        {
            "trace" => ConCalLogLevel.Trace,
            "debug" => ConCalLogLevel.Debug,
            "information" => ConCalLogLevel.Information,
            "warning" => ConCalLogLevel.Warning,
            "error" => ConCalLogLevel.Error,
            "critical" => ConCalLogLevel.Critical,
            "none" => ConCalLogLevel.None,
            _ => throw new ArgumentException(
                $"Unknown log level '{ConsoleTextSanitizer.Sanitize(value, 64)}'.", nameof(value)),
        };
    }
}
