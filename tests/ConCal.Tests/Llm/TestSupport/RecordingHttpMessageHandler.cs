using System.Net;
using System.Text;

namespace ConCal.Tests.Llm.TestSupport;

/// <summary>
/// Hand-written <see cref="HttpMessageHandler"/> test double: records every request (and its body, read at send
/// time) and answers through a caller-supplied responder, which may return a canned response or throw.
/// It never touches the network.
/// </summary>
internal sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    public const string SuccessText = "CANNED-MODEL-TEXT-3d2b";

    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;
    private readonly object _gate = new();
    private readonly List<HttpRequestMessage> _requests = [];
    private readonly List<string?> _requestBodies = [];

    public RecordingHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        => _responder = responder;

    public IReadOnlyList<HttpRequestMessage> Requests
    {
        get
        {
            lock (_gate)
            {
                return [.. _requests];
            }
        }
    }

    public IReadOnlyList<string?> RequestBodies
    {
        get
        {
            lock (_gate)
            {
                return [.. _requestBodies];
            }
        }
    }

    public int CallCount => Requests.Count;

    /// <summary>Always answers 200 with a real <c>generateContent</c> JSON shape carrying <paramref name="text"/>.</summary>
    public static RecordingHttpMessageHandler Success(string text = SuccessText)
        => new((_, _) => Task.FromResult(GeminiSuccess(text)));

    /// <summary>Always answers with a Gemini error envelope and the given status (plus optional raw <c>Retry-After</c>).</summary>
    public static RecordingHttpMessageHandler Error(
        HttpStatusCode status, string apiStatus, string message = "canned failure", string? retryAfter = null)
        => new((_, _) => Task.FromResult(GeminiError(status, apiStatus, message, retryAfter)));

    /// <summary>Always throws <paramref name="exception"/> from <c>SendAsync</c>.</summary>
    public static RecordingHttpMessageHandler Throwing(Exception exception)
        => new((_, _) => throw exception);

    public static HttpResponseMessage GeminiSuccess(string text)
    {
        var body = "{\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":\""
                   + text + "\"}]},\"finishReason\":\"STOP\"}]}";
        return Json(HttpStatusCode.OK, body);
    }

    public static HttpResponseMessage GeminiError(
        HttpStatusCode status, string apiStatus, string message, string? retryAfter = null)
    {
        var body = "{\"error\":{\"code\":" + (int)status + ",\"message\":\"" + message + "\",\"status\":\""
                   + apiStatus + "\"}}";
        var response = Json(status, body);
        if (retryAfter is not null)
        {
            response.Headers.TryAddWithoutValidation("Retry-After", retryAfter).Should().BeTrue();
        }

        return response;
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string body)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    /// <summary>Answers <paramref name="status"/> with a raw <paramref name="body"/> of the given media type (or none).</summary>
    public static HttpResponseMessage Raw(HttpStatusCode status, string body, string? mediaType)
    {
        var content = new StringContent(body, Encoding.UTF8);
        content.Headers.ContentType = mediaType is null
            ? null
            : new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
        return new HttpResponseMessage(status) { Content = content };
    }

    /// <summary>Always answers with a raw body (see <see cref="Raw"/>).</summary>
    public static RecordingHttpMessageHandler RawError(HttpStatusCode status, string body, string? mediaType = "application/json")
        => new((_, _) => Task.FromResult(Raw(status, body, mediaType)));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(CancellationToken.None);
        lock (_gate)
        {
            _requests.Add(request);
            _requestBodies.Add(body);
        }

        return await _responder(request, cancellationToken);
    }
}
