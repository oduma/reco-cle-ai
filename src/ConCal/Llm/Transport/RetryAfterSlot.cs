namespace ConCal.Llm.Transport;

/// <summary>Mutable reference box that carries the last captured <c>Retry-After</c> value back to the caller.</summary>
internal sealed class RetryAfterSlot
{
    public string? RetryAfter { get; set; }
}
