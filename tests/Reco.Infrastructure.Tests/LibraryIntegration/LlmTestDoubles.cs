using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

/// <summary>One request seen by <see cref="FakeHttpMessageHandler"/>, with its body read eagerly.</summary>
internal sealed record RecordedRequest(HttpMethod Method, Uri Uri, string? Body)
{
    public JsonElement Json => JsonDocument.Parse(Body!).RootElement;
}

/// <summary>
/// Scripted <see cref="HttpMessageHandler"/>: each request records itself and dequeues the next responder.
/// </summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>> _responders = new();

    public List<RecordedRequest> Requests { get; } = [];

    public FakeHttpMessageHandler Enqueue(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responders.Enqueue(responder);
        return this;
    }

    public FakeHttpMessageHandler Respond(HttpStatusCode status, string body = "") =>
        Enqueue((_, _) => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        }));

    public FakeHttpMessageHandler Throw(Exception exception) =>
        Enqueue((_, _) => Task.FromException<HttpResponseMessage>(exception));

    /// <summary>Never answers; completes only when the request token is cancelled (HttpClient timeout or caller).</summary>
    public FakeHttpMessageHandler Hang() =>
        Enqueue(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("unreachable");
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(request.Method, request.RequestUri!, body));
        return await _responders.Dequeue()(request, cancellationToken);
    }
}

/// <summary>Records every formatted log message (and exception text) written through it.</summary>
internal sealed class CapturingLogger<T> : ILogger<T>
{
    public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();

    public string AllText => string.Join('\n', Entries.Select(e => e.Text));

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Entries.Enqueue((logLevel, formatter(state, exception) + (exception is null ? string.Empty : "\n" + exception)));
}

/// <summary>Captures log output of every category created by an <see cref="ILoggerFactory"/>.</summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Lines { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, Lines);

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue($"{category}: {formatter(state, exception)} {exception}");
    }
}

/// <summary>In-memory <see cref="IAppSettingsReader"/>: stored values win, otherwise the caller's fallback.</summary>
internal sealed class FakeSettingsReader : IAppSettingsReader
{
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

    public List<(string Key, string Fallback)> StringReads { get; } = [];

    public FakeSettingsReader Set(string key, string value)
    {
        _values[key] = value;
        return this;
    }

    public Task<string> GetStringAsync(SettingKey key, string fallback, CancellationToken cancellationToken = default)
    {
        StringReads.Add((key.Value, fallback));
        return Task.FromResult(_values.TryGetValue(key.Value, out var value) ? value : fallback);
    }

    public Task<int> GetIntAsync(SettingKey key, int fallback, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<double> GetDoubleAsync(SettingKey key, double fallback, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<bool> GetBoolAsync(SettingKey key, bool fallback, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

/// <summary>Records requested retry delays and completes instantly (honouring cancellation).</summary>
internal sealed class RecordingDelay
{
    public List<TimeSpan> Delays { get; } = [];

    public Task Invoke(TimeSpan delay, CancellationToken cancellationToken)
    {
        Delays.Add(delay);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
