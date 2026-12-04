using System.Net;

namespace ConCal.Tests.Llm.TestSupport;

/// <summary>Proves the test double itself behaves as the transport tests assume.</summary>
public class RecordingHttpMessageHandlerTests
{
    [Fact]
    public async Task Success_ReturnsCannedGenerateContentJson_AndRecordsRequestAndBody()
    {
        var handler = RecordingHttpMessageHandler.Success("hi");
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.invalid/x")
        {
            Content = new StringContent("BODY-1"),
        };

        using var response = await invoker.SendAsync(request, CancellationToken.None);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(
            "{\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":\"hi\"}]},\"finishReason\":\"STOP\"}]}");
        handler.CallCount.Should().Be(1);
        handler.Requests.Should().ContainSingle().Which.Should().BeSameAs(request);
        handler.RequestBodies.Should().Equal("BODY-1");
    }

    [Fact]
    public async Task Send_WithoutContent_RecordsNullBody()
    {
        var handler = RecordingHttpMessageHandler.Success();
        using var invoker = new HttpMessageInvoker(handler);

        using var response = await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://example.invalid/"), CancellationToken.None);

        handler.RequestBodies.Should().Equal([null]);
    }

    [Fact]
    public async Task Error_WithRetryAfter_ReturnsGeminiErrorEnvelopeAndHeader()
    {
        var handler = RecordingHttpMessageHandler.Error((HttpStatusCode)429, "RESOURCE_EXHAUSTED", "slow down", "12");
        using var invoker = new HttpMessageInvoker(handler);

        using var response = await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Post, "https://example.invalid/"), CancellationToken.None);

        ((int)response.StatusCode).Should().Be(429);
        response.Headers.RetryAfter!.ToString().Should().Be("12");
        (await response.Content.ReadAsStringAsync()).Should().Be(
            "{\"error\":{\"code\":429,\"message\":\"slow down\",\"status\":\"RESOURCE_EXHAUSTED\"}}");
    }

    [Fact]
    public async Task Error_WithoutRetryAfter_HasNoHeader()
    {
        var handler = RecordingHttpMessageHandler.Error(HttpStatusCode.ServiceUnavailable, "UNAVAILABLE");
        using var invoker = new HttpMessageInvoker(handler);

        using var response = await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Post, "https://example.invalid/"), CancellationToken.None);

        response.Headers.RetryAfter.Should().BeNull();
    }

    [Fact]
    public async Task Throwing_ThrowsTheSuppliedInstance_AfterRecording()
    {
        var boom = new HttpRequestException("boom");
        var handler = RecordingHttpMessageHandler.Throwing(boom);
        using var invoker = new HttpMessageInvoker(handler);

        var act = () => invoker.SendAsync(new HttpRequestMessage(HttpMethod.Post, "https://example.invalid/"), CancellationToken.None);

        (await act.Should().ThrowAsync<HttpRequestException>()).Which.Should().BeSameAs(boom);
        handler.CallCount.Should().Be(1);
    }
}
