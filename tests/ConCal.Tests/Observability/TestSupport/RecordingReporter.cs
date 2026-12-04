using ConCal.Observability;

namespace ConCal.Tests.Observability.TestSupport;

/// <summary>Thread-safe in-memory <see cref="IConCalReporter"/> that records every write (all levels enabled).</summary>
internal sealed class RecordingReporter : IConCalReporter
{
    private readonly Lock _gate = new();
    private readonly List<(ConCalLogLevel Level, string Message)> _entries = [];

    public IReadOnlyList<(ConCalLogLevel Level, string Message)> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    public IReadOnlyList<string> Messages => [.. Entries.Select(e => e.Message)];

    public bool IsEnabled(ConCalLogLevel level) => true;

    public void Write(ConCalLogLevel level, string message)
    {
        lock (_gate)
        {
            _entries.Add((level, message));
        }
    }
}
