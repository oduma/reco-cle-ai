namespace ConCal.Pipeline.Planning;

/// <summary>A distinct credit to decompose in Stage 1A: its cache key and the first-seen trimmed raw value.</summary>
internal sealed record CreditWorkItem(string CreditKey, string RawCredit);
