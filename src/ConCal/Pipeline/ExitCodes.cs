namespace ConCal.Pipeline;

/// <summary>ConCal process exit codes.</summary>
internal static class ExitCodes
{
    /// <summary>The run completed with nothing left to do.</summary>
    public const int Success = 0;

    /// <summary>The run failed, halted, or completed with errors (pending tracks or failed batches remain).</summary>
    public const int RuntimeFailure = 1;

    /// <summary>Configuration or startup validation failed before any work began.</summary>
    public const int StartupFailure = 2;

    /// <summary>The user requested shutdown (128 + SIGINT).</summary>
    public const int Cancelled = 130;
}
