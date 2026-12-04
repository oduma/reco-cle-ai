using ConCal.Observability.Reports;

namespace ConCal.Pipeline;

/// <summary>How a run ended and the process exit code it maps to (see <see cref="ExitCodes"/>).</summary>
internal sealed record RunResult(RunOutcome Outcome, int ExitCode);
