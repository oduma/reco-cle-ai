namespace ConCal.Observability;

/// <summary>ConCal's dependency-free log levels; declaration order defines severity for comparisons.</summary>
internal enum ConCalLogLevel
{
    Trace,
    Debug,
    Information,
    Warning,
    Error,
    Critical,
    None,
}
