using System.Net;
using System.Text;
using System.Text.Json;
using ConCal.Llm.Transport;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Transport;

/// <summary>
/// Issue #117: Retry-After capture into the ambient <see cref="RetryAfterSlot"/>.
/// Issue #139 / Epic #138 FR-1, AC-1..AC-6: safe structured Google error extraction.
/// </summary>
public class RetryAfterCapturingHandlerTests
{
    private const string Key = "SENTINEL-KEY-77ab3c-do-not-leak";
    private const string RawSentinel = "SENTINEL-RAW-0f9e-do-not-leak";
    private const string LeakedMessage = "Your API key was reported as leaked. Please use another API key.";

    private static async Task<HttpResponseMessage> SendThrough(HttpMessageHandler inner, string? apiKey = null)
    {
        using var invoker = new HttpMessageInvoker(new RetryAfterCapturingHandler(apiKey) { InnerHandler = inner });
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

    // ------------------------------------------------------------------ Epic #138 FR-1: structured extraction

    private static string Envelope(object error) => JsonSerializer.Serialize(new { error });

    private static string Envelope(string? message, string? status) =>
        Envelope(new { code = 403, message, status });

    private static async Task<RetryAfterSlot> CaptureAsync(
        HttpResponseMessage response, string? apiKey = Key, RetryAfterSlot? slot = null)
    {
        slot ??= new RetryAfterSlot();
        RetryAfterCapturingHandler.Current = slot;
        using var _ = await SendThrough(new RecordingHttpMessageHandler((_, _) => Task.FromResult(response)), apiKey);
        return slot;
    }

    private static Task<RetryAfterSlot> CaptureJsonAsync(string body, string? apiKey = Key, string mediaType = "application/json") =>
        CaptureAsync(RecordingHttpMessageHandler.Raw(HttpStatusCode.Forbidden, body, mediaType), apiKey);

    [Theory]
    [InlineData("application/json")]
    [InlineData("application/problem+json")]
    [InlineData("APPLICATION/JSON")]
    [InlineData("application/vnd.google+JSON")]
    public async Task ErrorJson_ExtractsStatusAndMessage(string mediaType)
    {
        var slot = await CaptureJsonAsync(Envelope(LeakedMessage, "PERMISSION_DENIED"), mediaType: mediaType);

        slot.ProviderStatus.Should().Be("PERMISSION_DENIED");
        slot.ProviderMessage.Should().Be(LeakedMessage);
    }

    [Fact]
    public async Task ErrorJson_StatusOnly_LeavesMessageNull()
    {
        var slot = await CaptureJsonAsync(Envelope(new { code = 404, status = "NOT_FOUND" }));

        slot.ProviderStatus.Should().Be("NOT_FOUND");
        slot.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task ErrorJson_MessageOnly_LeavesStatusNull()
    {
        var slot = await CaptureJsonAsync(Envelope(new { code = 401, message = "Unauthenticated." }));

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().Be("Unauthenticated.");
    }

    [Theory]
    [InlineData("CANCELLED")]
    [InlineData("UNKNOWN")]
    [InlineData("INVALID_ARGUMENT")]
    [InlineData("DEADLINE_EXCEEDED")]
    [InlineData("NOT_FOUND")]
    [InlineData("ALREADY_EXISTS")]
    [InlineData("PERMISSION_DENIED")]
    [InlineData("RESOURCE_EXHAUSTED")]
    [InlineData("FAILED_PRECONDITION")]
    [InlineData("ABORTED")]
    [InlineData("OUT_OF_RANGE")]
    [InlineData("UNIMPLEMENTED")]
    [InlineData("INTERNAL")]
    [InlineData("UNAVAILABLE")]
    [InlineData("DATA_LOSS")]
    [InlineData("UNAUTHENTICATED")]
    public async Task CanonicalStatus_IsAccepted(string status)
    {
        var slot = await CaptureJsonAsync(Envelope("m", status));

        slot.ProviderStatus.Should().Be(status);
    }

    [Theory]
    [InlineData("permission_denied")]
    [InlineData(" PERMISSION_DENIED")]
    [InlineData("PERMISSION_DENIED ")]
    [InlineData("\u001b[31mPERMISSION_DENIED")]
    [InlineData(RawSentinel)]
    [InlineData(Key)]
    [InlineData("")]
    [InlineData("OK")]
    public async Task NonCanonicalStatus_IsRejected(string status)
    {
        var slot = await CaptureJsonAsync(Envelope("m", status));

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().Be("m");
    }

    [Theory]
    [InlineData("{\"error\":{\"status\":7,\"message\":42}}")]
    [InlineData("{\"error\":{\"status\":null,\"message\":null}}")]
    [InlineData("{\"error\":{\"status\":[\"NOT_FOUND\"],\"message\":{\"text\":\"x\"}}}")]
    [InlineData("{\"error\":{\"status\":true,\"message\":false}}")]
    public async Task NonStringStatusOrMessage_IsRejected(string body)
    {
        var slot = await CaptureJsonAsync(body);

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task Message_RedactsEveryKeyOccurrence()
    {
        var slot = await CaptureJsonAsync(Envelope($"key {Key} again {Key}{Key} end", "PERMISSION_DENIED"));

        slot.ProviderMessage.Should().Be("key [REDACTED] again [REDACTED][REDACTED] end");
    }

    [Fact]
    public async Task Message_RedactsBeforeTruncation_SoNoKeyPrefixSurvivesTheBoundary()
    {
        var message = new string('a', 190) + Key + " tail";

        var slot = await CaptureJsonAsync(Envelope(message, "PERMISSION_DENIED"));

        slot.ProviderMessage!.Length.Should().BeLessThanOrEqualTo(200);
        slot.ProviderMessage.Should().Be(new string('a', 190) + "[REDACT...");
        slot.ProviderMessage.Should().NotContain(Key[..5]);
    }

    [Fact]
    public async Task Message_WithoutKey_IsNotRedacted()
    {
        var slot = await CaptureJsonAsync(Envelope($"contains {Key}", "PERMISSION_DENIED"), apiKey: null);

        slot.ProviderMessage.Should().Be($"contains {Key}");
    }

    [Fact]
    public async Task Message_WithEmptyKey_IsNotRedacted()
    {
        var slot = await CaptureJsonAsync(Envelope("plain message", "PERMISSION_DENIED"), apiKey: string.Empty);

        slot.ProviderMessage.Should().Be("plain message");
    }

    [Fact]
    public async Task Message_IsSanitized_AndTrimmed()
    {
        var raw = "  \u001b[31mred\u001b[0m\r\nline\ttab\u0007‮flip\u001b]0;title\u0007 \u0085end  ";

        var slot = await CaptureJsonAsync(Envelope(raw, "PERMISSION_DENIED"));

        slot.ProviderMessage.Should().Be("red  line tabflip end");
    }

    [Fact]
    public async Task Message_LongerThan200_IsTruncatedWithEllipsis()
    {
        var slot = await CaptureJsonAsync(Envelope(new string('x', 500), "INTERNAL"));

        slot.ProviderMessage.Should().Be(new string('x', 197) + "...");
    }

    [Fact]
    public async Task Message_Truncation_NeverSplitsASurrogatePair()
    {
        var message = new string('x', 196) + "\U0001F3B5" + "yyyy";

        var slot = await CaptureJsonAsync(Envelope(message, "INTERNAL"));

        slot.ProviderMessage.Should().Be(new string('x', 196) + "...");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\u001b[31m\u001b[0m")]
    [InlineData("\r\n\t")]
    public async Task BlankOrEscapeOnlyMessage_IsNull(string message)
    {
        var slot = await CaptureJsonAsync(Envelope(message, "PERMISSION_DENIED"));

        slot.ProviderMessage.Should().BeNull();
        slot.ProviderStatus.Should().Be("PERMISSION_DENIED");
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("text/plain")]
    [InlineData("application/xml")]
    [InlineData("application/jsonx")]
    [InlineData(null)]
    public async Task NonJsonContentType_IsIgnored(string? mediaType)
    {
        var body = Envelope(RawSentinel, "PERMISSION_DENIED");

        var slot = await CaptureAsync(RecordingHttpMessageHandler.Raw(HttpStatusCode.Forbidden, body, mediaType));

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
    }

    [Theory]
    [InlineData("<html>" + RawSentinel + "</html>")]
    [InlineData("{ not json " + RawSentinel)]
    [InlineData("")]
    [InlineData("[{\"error\":{\"message\":\"" + RawSentinel + "\",\"status\":\"PERMISSION_DENIED\"}}]")]
    [InlineData("\"" + RawSentinel + "\"")]
    [InlineData("42")]
    [InlineData("{\"raw\":\"" + RawSentinel + "\"}")]
    [InlineData("{\"error\":\"" + RawSentinel + "\"}")]
    [InlineData("{\"error\":[\"" + RawSentinel + "\"]}")]
    [InlineData("{\"error\":null}")]
    public async Task MalformedOrWrongShapeJson_YieldsNothing(string body)
    {
        var slot = await CaptureJsonAsync(body);

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task ExtraFields_AreIgnored()
    {
        var body = JsonSerializer.Serialize(new
        {
            error = new { code = 403, message = "Denied.", status = "PERMISSION_DENIED", details = new[] { RawSentinel }, errors = RawSentinel },
            raw = RawSentinel,
            debug = RawSentinel,
        });

        var slot = await CaptureJsonAsync(body);

        slot.ProviderStatus.Should().Be("PERMISSION_DENIED");
        slot.ProviderMessage.Should().Be("Denied.");
    }

    [Fact]
    public async Task DeclaredContentLengthOver16KiB_IsNotRead()
    {
        var content = new TrackingContent(Encoding.UTF8.GetBytes(Envelope(RawSentinel, "PERMISSION_DENIED")), 16_385);
        var response = new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = content };

        var slot = await CaptureAsync(response);

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
        content.Serialized.Should().BeFalse("an oversized body must not be read at all");
    }

    [Fact]
    public async Task DeclaredContentLengthAtCap_IsRead()
    {
        var body = Envelope("Denied.", "PERMISSION_DENIED");
        body += new string(' ', 16_384 - Encoding.UTF8.GetByteCount(body));
        var content = new TrackingContent(Encoding.UTF8.GetBytes(body), 16_384);

        var slot = await CaptureAsync(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = content });

        slot.ProviderStatus.Should().Be("PERMISSION_DENIED");
        slot.ProviderMessage.Should().Be("Denied.");
    }

    [Fact]
    public async Task UndeclaredLengthBodyOver16KiBChars_IsDiscarded()
    {
        var body = Envelope(RawSentinel + new string('x', 16_384), "PERMISSION_DENIED");
        var content = new TrackingContent(Encoding.UTF8.GetBytes(body), declaredLength: null);

        var slot = await CaptureAsync(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = content });

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task NonSeekableStreamContent_RemainsReadableAfterExtraction()
    {
        var body = Envelope(LeakedMessage, "PERMISSION_DENIED");
        var content = new StreamContent(new NonSeekableStream(Encoding.UTF8.GetBytes(body)));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        var slot = new RetryAfterSlot();
        RetryAfterCapturingHandler.Current = slot;

        using var response = await SendThrough(
            new RecordingHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = content })),
            Key);

        slot.ProviderStatus.Should().Be("PERMISSION_DENIED");
        (await response.Content.ReadAsStringAsync()).Should().Be(body);
    }

    [Fact]
    public async Task SuccessResponse_BodyIsNeverRead_AndClearsStaleDiagnostics()
    {
        var slot = new RetryAfterSlot { ProviderStatus = "PERMISSION_DENIED", ProviderMessage = "stale" };
        var content = new TrackingContent(Encoding.UTF8.GetBytes(Envelope("x", "INTERNAL")), null);

        await CaptureAsync(new HttpResponseMessage(HttpStatusCode.OK) { Content = content }, slot: slot);

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
        content.Serialized.Should().BeFalse();
    }

    [Fact]
    public async Task ErrorWithoutStructuredDetail_ClearsStaleDiagnostics()
    {
        var slot = new RetryAfterSlot { ProviderStatus = "PERMISSION_DENIED", ProviderMessage = "stale" };

        await CaptureAsync(RecordingHttpMessageHandler.Raw(HttpStatusCode.BadGateway, "<html/>", "text/html"), slot: slot);

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task ErrorWithNullContent_YieldsNothing()
    {
        var slot = new RetryAfterSlot { ProviderStatus = "INTERNAL", ProviderMessage = "stale" };

        await CaptureAsync(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = null }, slot: slot);

        slot.ProviderStatus.Should().BeNull();
        slot.ProviderMessage.Should().BeNull();
    }

    [Fact]
    public async Task ErrorWithoutSlot_DoesNotReadBody()
    {
        RetryAfterCapturingHandler.Current = null;
        var content = new TrackingContent(Encoding.UTF8.GetBytes(Envelope("x", "INTERNAL")), null);

        using var _ = await SendThrough(
            new RecordingHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = content })),
            Key);

        content.Serialized.Should().BeFalse();
    }

    /// <summary>JSON content whose declared length can lie, recording whether the body was ever serialized.</summary>
    private sealed class TrackingContent : HttpContent
    {
        private readonly byte[] _bytes;
        private readonly long? _declaredLength;

        public TrackingContent(byte[] bytes, long? declaredLength)
        {
            _bytes = bytes;
            _declaredLength = declaredLength;
            Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        }

        public bool Serialized { get; private set; }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            Serialized = true;
            await stream.WriteAsync(_bytes);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = _declaredLength ?? 0;
            return _declaredLength is not null;
        }
    }

    private sealed class NonSeekableStream(byte[] bytes) : MemoryStream(bytes)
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
}
