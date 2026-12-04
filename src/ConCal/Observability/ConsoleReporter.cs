namespace ConCal.Observability;

/// <summary>
/// Thread-safe line reporter: filters by minimum level, sends <see cref="ConCalLogLevel.Error"/> and
/// <see cref="ConCalLogLevel.Critical"/> to stderr and everything else to stdout, one whole flushed line
/// per write. No timestamps, so output stays deterministic.
/// </summary>
internal sealed class ConsoleReporter : IConCalReporter
{
    private readonly Lock _gate = new();
    private readonly TextWriter _stdout;
    private readonly TextWriter _stderr;
    private readonly ConCalLogLevel _minimumLevel;

    public ConsoleReporter(TextWriter stdout, TextWriter stderr, ConCalLogLevel minimumLevel)
    {
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        _stdout = stdout;
        _stderr = stderr;
        _minimumLevel = minimumLevel;
    }

    public bool IsEnabled(ConCalLogLevel level) =>
        _minimumLevel != ConCalLogLevel.None && level != ConCalLogLevel.None && level >= _minimumLevel;

    public void Write(ConCalLogLevel level, string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!IsEnabled(level))
        {
            return;
        }

        var line = $"{Tag(level)} {message}";
        var writer = level >= ConCalLogLevel.Error ? _stderr : _stdout;

        lock (_gate)
        {
            writer.WriteLine(line);
            writer.Flush();
        }
    }

    private static string Tag(ConCalLogLevel level) => level switch
    {
        ConCalLogLevel.Trace => "[TRC]",
        ConCalLogLevel.Debug => "[DBG]",
        ConCalLogLevel.Information => "[INF]",
        ConCalLogLevel.Warning => "[WRN]",
        ConCalLogLevel.Error => "[ERR]",
        ConCalLogLevel.Critical => "[CRT]",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Undefined log level."),
    };
}
