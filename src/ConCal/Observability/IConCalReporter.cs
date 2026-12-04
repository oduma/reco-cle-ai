namespace ConCal.Observability;

/// <summary>
/// Writes already-formatted diagnostic lines. Callers sanitize untrusted fragments; implementations
/// do not re-sanitize the trusted message structure.
/// </summary>
internal interface IConCalReporter
{
    bool IsEnabled(ConCalLogLevel level);

    void Write(ConCalLogLevel level, string message);
}
