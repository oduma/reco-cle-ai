namespace ConCal.Persistence.Entities;

/// <summary>Row of <c>processing_status</c>: whether a library file has been processed (0 = no, 1 = yes).</summary>
internal sealed class ProcessingStatusEntity
{
    public string Filename { get; set; } = string.Empty;

    public int Processed { get; set; }
}
