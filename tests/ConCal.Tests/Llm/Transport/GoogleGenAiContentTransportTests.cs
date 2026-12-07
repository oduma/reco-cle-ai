using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ConCal.Configuration;
using ConCal.Llm.Transport;
using ConCal.Tests.Llm.TestSupport;
using Google.GenAI.Types;

namespace ConCal.Tests.Llm.Transport;

/// <summary>
/// Issue #117 / Epic #96 FR-1, AC-1, AC-2: the Google.GenAI SDK adapter, driven entirely through a fake
/// <see cref="HttpMessageHandler"/> (zero network calls).
/// </summary>
public class GoogleGenAiContentTransportTests
{
    private const string SentinelKey = "SENTINEL-KEY-5e1d8b-do-not-leak";
    private const string SentinelBody = "SENTINEL-BODY-a77f02-do-not-leak";
    private const string Model = "gemini-test-model-x9";
    private const string Payload = "PAYLOAD-SENTINEL-4410";

    private static IGeminiApiKeyGuard GuardReturning(string key = SentinelKey)
    {
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(key);
        return guard;
    }

    private static GoogleGenAiContentTransport Create(IGeminiApiKeyGuard guard, HttpMessageHandler handler)
        => new(guard, () => handler);

    private static Task<string?> Generate(
        IGeminiContentTransport transport, string model = Model, GenerateContentConfig? config = null,
        CancellationToken cancellationToken = default)
        => transport.GenerateAsync(model, Payload, config ?? new GenerateContentConfig(), cancellationToken);

    // ------------------------------------------------------------------ shape

    [Fact]
    public void Type_IsInternalSealed_AndImplementsSeam()
    {
        var type = typeof(GoogleGenAiContentTransport);

        type.IsSealed.Should().BeTrue();
        type.IsPublic.Should().BeFalse();
        typeof(IGeminiContentTransport).IsPublic.Should().BeFalse();
        type.Should().Implement<IGeminiContentTransport>();
    }

    [Fact]
    public void Constructor_NullGuard_Throws()
    {
        var act = () => new GoogleGenAiContentTransport(null!, () => RecordingHttpMessageHandler.Success());

        act.Should().Throw<ArgumentNullException>().WithParameterName("guard");
    }

    [Fact]
    public void Constructor_NullHandlerFactory_Throws()
    {
        var act = () => new GoogleGenAiContentTransport(GuardReturning(), null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("primaryHandlerFactory");
    }

    [Fact]
    public void ProductionConstructor_NullGuard_Throws()
    {
        var act = () => new GoogleGenAiContentTransport(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("guard");
    }

    [Fact]
    public void Constructing_NeverCallsGuard_NorHandlerFactory()
    {
        var guard = GuardReturning();
        var factoryCalls = 0;

        _ = new GoogleGenAiContentTransport(guard, () =>
        {
            factoryCalls++;
            return RecordingHttpMessageHandler.Success();
        });
        _ = new GoogleGenAiContentTransport(guard);

        guard.DidNotReceive().GetRequiredApiKey();
        factoryCalls.Should().Be(0);
    }

    // ------------------------------------------------------------------ success path

    [Fact]
    public async Task GenerateAsync_Success_ReturnsCandidateText()
    {
        var handler = RecordingHttpMessageHandler.Success("the model said hi");

        var text = await Generate(Create(GuardReturning(), handler));

        text.Should().Be("the model said hi");
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GenerateAsync_NoCandidates_ReturnsNull()
    {
        var handler = new RecordingHttpMessageHandler(
            (_, _) => Task.FromResult(RecordingHttpMessageHandler.Json(HttpStatusCode.OK, "{\"candidates\":[]}")));

        var text = await Generate(Create(GuardReturning(), handler));

        text.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_AuthenticatesWithHeader_NeverQueryKey()
    {
        var handler = RecordingHttpMessageHandler.Success();

        await Generate(Create(GuardReturning(), handler));

        var request = handler.Requests.Should().ContainSingle().Subject;
        request.Headers.GetValues("x-goog-api-key").Should().Equal(SentinelKey);
        request.RequestUri!.Query.Should().NotContain("key=");
        request.RequestUri.Query.Should().NotContain(SentinelKey);
        request.RequestUri.ToString().Should().NotContain(SentinelKey);
    }

    [Fact]
    public async Task GenerateAsync_RequestUriTargetsRequestedModel()
    {
        var handler = RecordingHttpMessageHandler.Success();

        await Generate(Create(GuardReturning(), handler), model: "gemini-other-model-q7");

        var uri = handler.Requests.Should().ContainSingle().Subject.RequestUri!;
        uri.AbsolutePath.Should().Contain("gemini-other-model-q7");
        uri.AbsolutePath.Should().EndWith(":generateContent");
        handler.Requests[0].Method.Should().Be(HttpMethod.Post);
    }

    [Fact]
    public async Task GenerateAsync_SendsPayloadAndConfigInRequestBody()
    {
        var handler = RecordingHttpMessageHandler.Success();
        var config = new GenerateContentConfig { ResponseMimeType = "application/json", Temperature = 0.25 };

        await Generate(Create(GuardReturning(), handler), config: config);

        var body = handler.RequestBodies.Should().ContainSingle().Subject;
        body.Should().Contain(Payload);
        body.Should().Contain("\"responseMimeType\":\"application/json\"");
        body.Should().Contain("\"temperature\":0.25");
    }

    [Fact]
    public async Task GenerateAsync_TwoSuccessfulCalls_CallGuardOnce_AndReuseClient()
    {
        var guard = GuardReturning();
        var factoryCalls = 0;
        var handler = RecordingHttpMessageHandler.Success();
        var transport = new GoogleGenAiContentTransport(guard, () =>
        {
            factoryCalls++;
            return handler;
        });

        (await Generate(transport)).Should().Be(RecordingHttpMessageHandler.SuccessText);
        (await Generate(transport)).Should().Be(RecordingHttpMessageHandler.SuccessText);

        guard.Received(1).GetRequiredApiKey();
        factoryCalls.Should().Be(1);
        handler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task GenerateAsync_ConcurrentFirstCalls_CreateClientOnlyOnce()
    {
        using var guardEntered = new ManualResetEventSlim();
        using var releaseGuard = new ManualResetEventSlim();
        var guardCalls = 0;
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(_ =>
        {
            Interlocked.Increment(ref guardCalls);
            guardEntered.Set();
            releaseGuard.Wait(TimeSpan.FromSeconds(10));
            return SentinelKey;
        });
        var handler = RecordingHttpMessageHandler.Success();
        var transport = Create(guard, handler);

        var first = Task.Run(() => Generate(transport));
        guardEntered.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue();
        var second = Task.Run(() => Generate(transport));
        await Task.Delay(200);
        releaseGuard.Set();
        var results = await Task.WhenAll(first, second);

        results.Should().AllBe(RecordingHttpMessageHandler.SuccessText);
        guardCalls.Should().Be(1);
        handler.CallCount.Should().Be(2);
    }

    // ------------------------------------------------------------------ missing key

    [Fact]
    public async Task GenerateAsync_GuardThrows_PropagatesSameInstance_WithoutCallingHandler()
    {
        var missing = new MissingGeminiApiKeyException();
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(_ => throw missing);
        var handler = RecordingHttpMessageHandler.Success();

        var act = () => Generate(Create(guard, handler));

        (await act.Should().ThrowExactlyAsync<MissingGeminiApiKeyException>()).Which.Should().BeSameAs(missing);
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task GenerateAsync_GuardThrows_IsNotCached_NextCallAsksGuardAgain()
    {
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(_ => throw new MissingGeminiApiKeyException(), _ => SentinelKey);
        var handler = RecordingHttpMessageHandler.Success();
        var transport = Create(guard, handler);

        var firstAttempt = () => Generate(transport);
        await firstAttempt.Should().ThrowExactlyAsync<MissingGeminiApiKeyException>();
        var text = await Generate(transport);

        text.Should().Be(RecordingHttpMessageHandler.SuccessText);
        guard.Received(2).GetRequiredApiKey();
        handler.Requests.Should().ContainSingle()
            .Which.Headers.GetValues("x-goog-api-key").Should().Equal(SentinelKey);
    }

    [Fact]
    public async Task ProductionConstructor_GuardThrows_PropagatesWithoutNetwork()
    {
        var missing = new MissingGeminiApiKeyException();
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(_ => throw missing);

        var act = () => Generate(new GoogleGenAiContentTransport(guard));

        (await act.Should().ThrowExactlyAsync<MissingGeminiApiKeyException>()).Which.Should().BeSameAs(missing);
    }

    // ------------------------------------------------------------------ HTTP failures

    [Fact]
    public async Task GenerateAsync_Http503_SingleAttempt_ThenTransportException()
    {
        var handler = RecordingHttpMessageHandler.Error(HttpStatusCode.ServiceUnavailable, "UNAVAILABLE");

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(503);
        ex.RetryAfter.Should().BeNull();
        ex.InnerException.Should().BeNull("the SDK ApiException echoes the provider response body");
        handler.CallCount.Should().Be(1, "the SDK's hidden retries must be disabled (Attempts = 1)");
    }

    [Fact]
    public async Task GenerateAsync_Http429WithRetryAfter_CapturesRawHeader()
    {
        var handler = RecordingHttpMessageHandler.Error((HttpStatusCode)429, "RESOURCE_EXHAUSTED", retryAfter: "12");

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(429);
        ex.RetryAfter.Should().Be("12");
        ex.InnerException.Should().BeNull();
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GenerateAsync_Http429WithoutRetryAfter_HasNullRetryAfter()
    {
        var handler = RecordingHttpMessageHandler.Error((HttpStatusCode)429, "RESOURCE_EXHAUSTED");

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(429);
        ex.RetryAfter.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_Http400_MapsStatus()
    {
        var handler = RecordingHttpMessageHandler.Error(HttpStatusCode.BadRequest, "INVALID_ARGUMENT");

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(400);
        ex.InnerException.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_RetryAfterSlotIsFreshPerCall_NoStaleValueLeaks()
    {
        var calls = 0;
        var handler = new RecordingHttpMessageHandler((_, _) =>
            Interlocked.Increment(ref calls) == 1
                ? Task.FromResult(RecordingHttpMessageHandler.GeminiError(
                    (HttpStatusCode)429, "RESOURCE_EXHAUSTED", "first", retryAfter: "12"))
                : throw new HttpRequestException("network down"));
        var transport = Create(GuardReturning(), handler);

        var first = () => Generate(transport);
        (await first.Should().ThrowExactlyAsync<GeminiTransportException>()).Which.RetryAfter.Should().Be("12");
        var second = () => Generate(transport);
        var ex = (await second.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;

        ex.HttpStatusCode.Should().BeNull();
        ex.RetryAfter.Should().BeNull("each call installs a fresh RetryAfterSlot");
    }

    [Fact]
    public async Task GenerateAsync_ConcurrentCalls_EachCaptureTheirOwnRetryAfter()
    {
        using var bothArrived = new CountdownEvent(2);
        var handler = new RecordingHttpMessageHandler(async (request, _) =>
        {
            bothArrived.Signal();
            bothArrived.Wait(TimeSpan.FromSeconds(10));
            await Task.Yield();
            var retryAfter = request.RequestUri!.AbsolutePath.Contains("model-a") ? "5" : "7";
            return RecordingHttpMessageHandler.GeminiError(
                (HttpStatusCode)429, "RESOURCE_EXHAUSTED", "busy", retryAfter);
        });
        var transport = Create(GuardReturning(), handler);

        async Task<GeminiTransportException> Capture(string model)
        {
            try
            {
                await Generate(transport, model: model);
            }
            catch (GeminiTransportException ex)
            {
                return ex;
            }

            throw new InvalidOperationException("expected a GeminiTransportException");
        }

        var a = Task.Run(() => Capture("model-a"));
        var b = Task.Run(() => Capture("model-b"));
        await Task.WhenAll(a, b);

        (await a).RetryAfter.Should().Be("5");
        (await b).RetryAfter.Should().Be("7");
    }

    // ------------------------------------------------------------------ network failures

    [Fact]
    public async Task GenerateAsync_HandlerThrowsHttpRequestExceptionWithoutStatus_WrapsWithNullStatus()
    {
        var network = new HttpRequestException("connection refused");
        var handler = RecordingHttpMessageHandler.Throwing(network);

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().BeNull();
        ex.RetryAfter.Should().BeNull();
        ex.InnerException.Should().BeSameAs(network);
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GenerateAsync_HandlerThrowsHttpRequestExceptionWithStatus_WrapsWithThatStatus()
    {
        var network = new HttpRequestException("bad gateway", null, HttpStatusCode.BadGateway);
        var handler = RecordingHttpMessageHandler.Throwing(network);

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(502);
        ex.InnerException.Should().BeSameAs(network);
    }

    // ------------------------------------------------------------------ cancellation

    [Fact]
    public async Task GenerateAsync_PreCancelledToken_PropagatesOperationCanceled_Unwrapped()
    {
        var handler = new RecordingHttpMessageHandler((_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(RecordingHttpMessageHandler.GeminiSuccess("never"));
        });
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => Generate(Create(GuardReturning(), handler), cancellationToken: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task GenerateAsync_CancelledInFlight_PropagatesOperationCanceled_Unwrapped()
    {
        using var entered = new SemaphoreSlim(0);
        var handler = new RecordingHttpMessageHandler(async (_, ct) =>
        {
            entered.Release();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return RecordingHttpMessageHandler.GeminiSuccess("never");
        });
        using var cts = new CancellationTokenSource();
        var call = Generate(Create(GuardReturning(), handler), cancellationToken: cts.Token);

        (await entered.WaitAsync(TimeSpan.FromSeconds(10))).Should().BeTrue();
        await cts.CancelAsync();
        var act = () => call;

        var thrown = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
        thrown.Should().NotBeOfType<GeminiTransportException>();
    }

    // ------------------------------------------------------------------ leak safety

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "INVALID_ARGUMENT")]
    [InlineData((HttpStatusCode)429, "RESOURCE_EXHAUSTED")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "UNAVAILABLE")]
    [InlineData(HttpStatusCode.Forbidden, "PERMISSION_DENIED")]
    public async Task TransportExceptionMessage_NeverContainsKeyOrRawBody(HttpStatusCode status, string apiStatus)
    {
        var body = JsonSerializer.Serialize(new
        {
            error = new { code = (int)status, message = "echo key " + SentinelKey, status = apiStatus, details = new[] { SentinelBody } },
            raw = SentinelBody,
        });
        var handler = RecordingHttpMessageHandler.RawError(status, body);

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.Message.Should().Be($"Gemini request failed with HTTP {(int)status} ({apiStatus}): echo key [REDACTED].");
        ex.Message.Should().NotContain(SentinelKey).And.NotContain(SentinelBody);
        ex.InnerException.Should().BeNull();
        ex.ToString().Should().NotContain(SentinelKey).And.NotContain(SentinelBody).And.NotContain(Payload);
    }

    // ------------------------------------------------------------------ Epic #138 FR-1: provider detail

    private const string LeakedMessage = "Your API key was reported as leaked. Please use another API key.";

    [Fact]
    public async Task GenerateAsync_Http403StructuredError_SurfacesSafeProviderDetail()
    {
        var handler = RecordingHttpMessageHandler.Error(HttpStatusCode.Forbidden, "PERMISSION_DENIED", LeakedMessage);

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(403);
        ex.ProviderStatus.Should().Be("PERMISSION_DENIED");
        ex.ProviderMessage.Should().Be(LeakedMessage);
        ex.InnerException.Should().BeNull();
        ex.Message.Should().Contain("HTTP 403 (PERMISSION_DENIED): " + LeakedMessage).And.NotContain("..");
    }

    [Fact]
    public async Task GenerateAsync_ProblemJsonStatusOnly_SurfacesStatus()
    {
        var handler = RecordingHttpMessageHandler.RawError(
            HttpStatusCode.NotFound, "{\"error\":{\"code\":404,\"status\":\"NOT_FOUND\"}}", "application/problem+json");

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(404);
        ex.ProviderStatus.Should().Be("NOT_FOUND");
        ex.ProviderMessage.Should().BeNull();
        ex.Message.Should().Be("Gemini request failed with HTTP 404 (NOT_FOUND).");
    }

    [Fact]
    public async Task GenerateAsync_MessageOnly_SurfacesMessage()
    {
        var handler = RecordingHttpMessageHandler.RawError(
            HttpStatusCode.Unauthorized, "{\"error\":{\"code\":401,\"message\":\"Request had invalid credentials\"}}");

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.ProviderStatus.Should().BeNull();
        ex.Message.Should().Be("Gemini request failed with HTTP 401: Request had invalid credentials.");
    }

    [Fact]
    public async Task GenerateAsync_NonSeekableStreamBody_StillYieldsRealStatusAndDetail()
    {
        var body = "{\"error\":{\"code\":403,\"message\":\"" + LeakedMessage + "\",\"status\":\"PERMISSION_DENIED\"}}";
        var handler = new RecordingHttpMessageHandler((_, _) =>
        {
            var content = new StreamContent(new ForwardOnlyStream(Encoding.UTF8.GetBytes(body)));
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = content });
        });

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(403);
        ex.ProviderStatus.Should().Be("PERMISSION_DENIED");
        ex.ProviderMessage.Should().Be(LeakedMessage);
    }

    [Theory]
    [InlineData("text/html", "<html>SENTINEL-BODY-a77f02-do-not-leak</html>")]
    [InlineData("text/plain", "SENTINEL-BODY-a77f02-do-not-leak")]
    [InlineData(null, "SENTINEL-BODY-a77f02-do-not-leak")]
    [InlineData("application/json", "{ broken SENTINEL-BODY-a77f02-do-not-leak")]
    [InlineData("application/json", "{\"error\":\"SENTINEL-BODY-a77f02-do-not-leak\"}")]
    public async Task GenerateAsync_UnstructuredErrorBodies_NeverLeak_AndKeepStatus(string? mediaType, string body)
    {
        var handler = RecordingHttpMessageHandler.RawError(HttpStatusCode.Forbidden, body, mediaType);

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(403);
        ex.ProviderStatus.Should().BeNull();
        ex.ProviderMessage.Should().BeNull();
        ex.InnerException.Should().BeNull();
        ex.Message.Should().Be("Gemini request failed with HTTP 403.");
        ex.ToString().Should().NotContain(SentinelBody);
    }

    [Fact]
    public async Task GenerateAsync_OversizedJsonError_NeverLeaks_AndKeepsStatus()
    {
        var body = "{\"error\":{\"code\":403,\"message\":\"" + SentinelBody + new string('x', 17_000)
                   + "\",\"status\":\"PERMISSION_DENIED\"}}";
        var handler = RecordingHttpMessageHandler.RawError(HttpStatusCode.Forbidden, body);

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.HttpStatusCode.Should().Be(403);
        ex.ProviderStatus.Should().BeNull();
        ex.ProviderMessage.Should().BeNull();
        ex.ToString().Should().NotContain(SentinelBody);
    }

    [Fact]
    public async Task GenerateAsync_RedactsKey_AndCallsGuardOncePerClient()
    {
        var guard = GuardReturning();
        var handler = RecordingHttpMessageHandler.Error(
            HttpStatusCode.Forbidden, "PERMISSION_DENIED", new string('a', 190) + SentinelKey + " tail");
        var transport = Create(guard, handler);

        var first = () => Generate(transport);
        var ex1 = (await first.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        var second = () => Generate(transport);
        var ex2 = (await second.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;

        foreach (var ex in new[] { ex1, ex2 })
        {
            ex.ProviderMessage.Should().Be(new string('a', 190) + "[REDACT...");
            ex.ToString().Should().NotContain(SentinelKey[..8]);
        }

        guard.Received(1).GetRequiredApiKey();
    }

    [Fact]
    public async Task GenerateAsync_StructuredErrorThenNetworkFailure_NoStaleDetail()
    {
        var calls = 0;
        var handler = new RecordingHttpMessageHandler((_, _) =>
            Interlocked.Increment(ref calls) == 1
                ? Task.FromResult(RecordingHttpMessageHandler.GeminiError(HttpStatusCode.Forbidden, "PERMISSION_DENIED", "denied"))
                : Task.FromResult(RecordingHttpMessageHandler.Raw(HttpStatusCode.BadGateway, "<html/>", "text/html")));
        var transport = Create(GuardReturning(), handler);

        var first = () => Generate(transport);
        (await first.Should().ThrowExactlyAsync<GeminiTransportException>()).Which.ProviderStatus.Should().Be("PERMISSION_DENIED");
        var second = () => Generate(transport);
        var ex = (await second.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;

        ex.HttpStatusCode.Should().Be(502);
        ex.ProviderStatus.Should().BeNull();
        ex.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_NetworkFailure_HasNoProviderDetail()
    {
        var handler = RecordingHttpMessageHandler.Throwing(new HttpRequestException("down"));

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.ProviderStatus.Should().BeNull();
        ex.ProviderMessage.Should().BeNull();
    }

    private sealed class ForwardOnlyStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
    }

    [Fact]
    public async Task NetworkFailure_RealisticInner_FullChainNeverContainsKeyBodyOrPayload()
    {
        var handler = RecordingHttpMessageHandler.Throwing(new HttpRequestException("Connection refused"));

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.InnerException.Should().BeOfType<HttpRequestException>();
        ex.ToString().Should().NotContain(SentinelKey).And.NotContain(SentinelBody).And.NotContain(Payload);
    }

    // ------------------------------------------------------------------ production handler

    [Fact]
    public void CreateDefaultHandler_RecyclesPooledConnections_SoDnsChangesAreHonoured()
    {
        using var handler = GoogleGenAiContentTransport.CreateDefaultHandler();

        handler.PooledConnectionLifetime.Should().Be(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task TransportExceptionMessage_NetworkFailure_NeverContainsInnerText()
    {
        var handler = RecordingHttpMessageHandler.Throwing(new HttpRequestException(SentinelBody + SentinelKey));

        var act = () => Generate(Create(GuardReturning(), handler));

        var ex = (await act.Should().ThrowExactlyAsync<GeminiTransportException>()).Which;
        ex.Message.Should().NotContain(SentinelKey).And.NotContain(SentinelBody);
    }
}
