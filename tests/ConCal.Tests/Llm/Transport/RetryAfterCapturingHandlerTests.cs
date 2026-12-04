using System.Net;
using ConCal.Llm.Transport;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Transport;

/// <summary>Issue #117: Retry-After capture into the ambient <see cref="RetryAfterSlot"/>.</summary>
public class RetryAfterCapturingHandlerTests
{
    private static async Task<HttpResponseMessage> SendThrough(HttpMessageHandler inner)
    {
        using var invoker = new HttpMessageInvoker(new RetryAfterCapturingHandler { InnerHandler = inner });
        return await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Post, "https://example.invalid/"), CancellationToken.None);
    }

    [Fact]
    public void Type_IsInternalDelegatingHandler()
    {
        typeof(RetryAfterCapturingHandler).IsPublic.Should().BeFalse();
        typeof(RetryAfterCapturingHandler).Should().BeDerivedFrom<DelegatingHandler>();
    }

    [Fact]
    public void Current_RoundTripsInstalledSlot()
    {
        var slot = new RetryAfterSlot();

        RetryAfterCapturingHandler.Current = slot;

        RetryAfterCapturingHandler.Current.Should().BeSameAs(slot);
        RetryAfterCapturingHandler.Current = null;
        RetryAfterCapturingHandler.Current.Should().BeNull();
    }

    [Fact]
    public async Task Send_WithNoSlotInstalled_DoesNotThrow_AndReturnsInnerResponse()
    {
        RetryAfterCapturingHandler.Current = null;
        var inner = RecordingHttpMessageHandler.Error((HttpStatusCode)429, "RESOURCE_EXHAUSTED", retryAfter: "12");

        using var response = await SendThrough(inner);

        ((int)response.StatusCode).Should().Be(429);
        inner.CallCount.Should().Be(1);
        RetryAfterCapturingHandler.Current.Should().BeNull();
    }

    [Fact]
    public async Task Send_WithSlotInstalled_RecordsDeltaSecondsHeader()
    {
        var slot = new RetryAfterSlot();
        RetryAfterCapturingHandler.Current = slot;

        using var response = await SendThrough(
            RecordingHttpMessageHandler.Error((HttpStatusCode)429, "RESOURCE_EXHAUSTED", retryAfter: "12"));

        slot.RetryAfter.Should().Be("12");
    }

    [Fact]
    public async Task Send_WithSlotInstalled_RecordsHttpDateHeaderRaw()
    {
        var slot = new RetryAfterSlot();
        RetryAfterCapturingHandler.Current = slot;

        using var response = await SendThrough(
            RecordingHttpMessageHandler.Error(HttpStatusCode.ServiceUnavailable, "UNAVAILABLE",
                retryAfter: "Wed, 21 Oct 2026 07:28:00 GMT"));

        slot.RetryAfter.Should().Be("Wed, 21 Oct 2026 07:28:00 GMT");
    }

    [Fact]
    public async Task Send_ResponseWithoutHeader_OverwritesSlotWithNull()
    {
        var slot = new RetryAfterSlot { RetryAfter = "stale" };
        RetryAfterCapturingHandler.Current = slot;

        using var response = await SendThrough(RecordingHttpMessageHandler.Success());

        slot.RetryAfter.Should().BeNull();
    }

    [Fact]
    public async Task Send_ReturnsTheInnerResponseInstance()
    {
        RetryAfterCapturingHandler.Current = new RetryAfterSlot();
        var canned = RecordingHttpMessageHandler.GeminiSuccess("x");
        var inner = new RecordingHttpMessageHandler((_, _) => Task.FromResult(canned));

        using var response = await SendThrough(inner);

        response.Should().BeSameAs(canned);
    }
}
