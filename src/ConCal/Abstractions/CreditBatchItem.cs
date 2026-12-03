namespace ConCal.Abstractions;

/// <summary>One raw artist credit to decompose.</summary>
/// <param name="Id">Caller-assigned correlation id, unique within the batch (CN-2).</param>
/// <param name="RawCredit">The raw credit text.</param>
public sealed record CreditBatchItem(int Id, string RawCredit);
