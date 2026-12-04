namespace ConCal.Llm.Transport;

/// <summary>
/// Records each response's raw <c>Retry-After</c> header into the ambient <see cref="RetryAfterSlot"/>, because the
/// <c>Google.GenAI</c> SDK exceptions do not expose response headers.
/// </summary>
internal sealed class RetryAfterCapturingHandler : DelegatingHandler
{
    private static readonly AsyncLocal<RetryAfterSlot?> Ambient = new();

    /// <summary>The ambient slot for the current async flow, or <see langword="null"/> when none is installed.</summary>
    public static RetryAfterSlot? Current
    {
        get => Ambient.Value;
        set => Ambient.Value = value;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (Current is { } slot)
        {
            slot.RetryAfter = response.Headers.RetryAfter?.ToString();
        }

        return response;
    }
}
