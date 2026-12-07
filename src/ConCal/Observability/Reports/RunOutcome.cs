namespace ConCal.Observability.Reports;

/// <summary>How a ConCal run ended.</summary>
internal enum RunOutcome
{
    Completed,
    CompletedWithErrors,
    HaltedByCircuitBreaker,
    CancelledByUser,
    HaltedByFatalError,
}
