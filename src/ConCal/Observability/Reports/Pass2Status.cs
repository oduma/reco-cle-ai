namespace ConCal.Observability.Reports;

/// <summary>Whether Pass 2 ran, and if not, why.</summary>
internal enum Pass2Status
{
    Completed,
    DisabledByConfiguration,
    SkippedCancelledByUser,
    SkippedHaltedByCircuitBreaker,
    SkippedIncompletePass1,
    SkippedHaltedByFatalError,
}
