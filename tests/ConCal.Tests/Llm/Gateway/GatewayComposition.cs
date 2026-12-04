using System.Net;
using System.Text.Json;
using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm;
using ConCal.Tests.Llm.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Composes the gateway the way a host does: <c>AddConCalConfiguration(in-memory)</c> + a substituted
/// <see cref="IGeminiApiKeyGuard"/> + a <see cref="ManualTimeProvider"/> registered first + the internal
/// <c>AddConCalLlm(handlerFactory)</c> seam, so the real <c>GoogleGenAiContentTransport</c> talks to a
/// <see cref="RecordingHttpMessageHandler"/> (zero network). Defaults: MaxRetries 1, Initial 1s, no jitter, no
/// throttle, 5 s per-attempt timeout.
/// </summary>
internal sealed class GatewayComposition : IDisposable
{
    public const string SentinelKey = "SENTINEL-API-KEY-8d13-do-not-leak";

    private readonly ServiceProvider _provider;

    public GatewayComposition(
        HttpMessageHandler handler,
        IGeminiApiKeyGuard? guard = null,
        IDictionary<string, string?>? overrides = null)
    {
        Guard = guard ?? GuardReturning(SentinelKey);
        Handler = handler;

        var settings = BaseSettings();
        foreach (var (key, value) in overrides ?? new Dictionary<string, string?>())
        {
            settings[key] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddConCalConfiguration(configuration);
        services.AddSingleton(Guard);
        services.AddConCalLlm(() => handler);
        _provider = services.BuildServiceProvider();
        Gateway = _provider.GetRequiredService<IConCalLlmGateway>();
    }

    public ManualTimeProvider Clock { get; } = new();

    public IGeminiApiKeyGuard Guard { get; }

    public HttpMessageHandler Handler { get; }

    public IConCalLlmGateway Gateway { get; }

    public int MaxRetries => int.Parse(BaseSettings()["Llm:Retry:MaxRetries"]!, System.Globalization.CultureInfo.InvariantCulture);

    public static TimeSpan AttemptTimeout => TimeSpan.FromSeconds(5);

    public static TimeSpan FirstBackoff => TimeSpan.FromSeconds(1);

    /// <summary>The most recently started call.</summary>
    public Task? Current { get; private set; }

    public static IGeminiApiKeyGuard GuardReturning(string key)
    {
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(key);
        return guard;
    }

    public static Dictionary<string, string?> BaseSettings() => new()
    {
        ["Database:ClementineDbPath"] = "/data/clementine.db",
        ["Database:OutputDbPath"] = "/data/out.db",
        ["Llm:Retry:MaxRetries"] = "1",
        ["Llm:Retry:InitialBackoffMs"] = "1000",
        ["Llm:Retry:MaxBackoffMs"] = "60000",
        ["Llm:Retry:UseJitter"] = "false",
        ["Llm:MinDelayBetweenRequestsMs"] = "0",
        ["Llm:RequestTimeoutSeconds"] = "5",
    };

    /// <summary>A 200 <c>generateContent</c> response whose candidate text is <paramref name="text"/>, JSON-escaped.</summary>
    public static HttpResponseMessage GeminiText(string text) =>
        RecordingHttpMessageHandler.Json(
            HttpStatusCode.OK,
            "{\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":"
            + JsonSerializer.Serialize(text) + "}]},\"finishReason\":\"STOP\"}]}");

    /// <summary>Starts a call on the thread pool so the test thread stays free to drive the clock.</summary>
    public Task<GatewayOutcome> Start(GatewayCase @case, BatchKind kind, CancellationToken ct = default)
    {
        var run = Task.Run(() => @case.Invoke(Gateway, kind, ct));
        Current = run;
        return run;
    }

    public Task<T> Finish<T>(Task<T> task) => task.WaitAsync(Clock.SafetyCap);

    public void Dispose() => _provider.Dispose();
}
