namespace ConCal.Llm.Transport;

/// <summary>
/// Records each response's raw <c>Retry-After</c> header, and for error responses the safe structured Google error
/// detail (see <see cref="GoogleApiErrorReader"/>), into the ambient <see cref="RetryAfterSlot"/>, because the
/// <c>Google.GenAI</c> SDK exceptions expose neither response headers nor a safe view of the body.
/// </summary>
/// <param name="apiKey">The active API key, redacted from any captured provider message; <see langword="null"/> skips redaction.</param>
internal sealed class RetryAfterCapturingHandler(string? apiKey = null) : DelegatingHandler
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
            slot.ProviderStatus = null;
            slot.ProviderMessage = null;
            if (!response.IsSuccessStatusCode)
            {
                (slot.ProviderStatus, slot.ProviderMessage) = await GoogleApiErrorReader
                    .ReadAsync(response.Content, apiKey, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        return response;
    }
}
