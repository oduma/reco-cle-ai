namespace ConCal.Llm.Transport;

/// <summary>
/// Mutable reference box that carries the last captured response metadata back to the caller: the raw
/// <c>Retry-After</c> value and the safe, allowlisted/redacted Google error <c>status</c> and <c>message</c>.
/// </summary>
internal sealed class RetryAfterSlot
{
    public string? RetryAfter { get; set; }

    /// <summary>The allowlisted <c>google.rpc.Code</c> name from the error envelope, or <see langword="null"/>.</summary>
    public string? ProviderStatus { get; set; }

    /// <summary>The key-redacted, sanitized, length-bounded error message, or <see langword="null"/>.</summary>
    public string? ProviderMessage { get; set; }
}
