namespace ConCal.Observability.Reports;

/// <summary>The three Pass 1 stages that report batch progress.</summary>
internal enum PipelineStage
{
    /// <summary>Stage 1A: unique credit decomposition.</summary>
    CreditDecomposition,

    /// <summary>Stage 1B: unique album curator extraction.</summary>
    AlbumCurators,

    /// <summary>Stage 1C: title extraction, assembly and atomic track commits.</summary>
    TrackAssembly,
}

internal static class PipelineStageExtensions
{
    public static string DisplayName(this PipelineStage stage) => stage switch
    {
        PipelineStage.CreditDecomposition => "Stage 1A (credits)",
        PipelineStage.AlbumCurators => "Stage 1B (albums)",
        PipelineStage.TrackAssembly => "Stage 1C (tracks)",
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Undefined pipeline stage."),
    };
}
