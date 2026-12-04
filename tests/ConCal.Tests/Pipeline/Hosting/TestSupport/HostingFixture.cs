using ConCal.Configuration;
using ConCal.Pipeline.Hosting;
using ConCal.Tests.Pipeline.Orchestration.TestSupport;
using ConCal.Tests.Pipeline.Startup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConCal.Tests.Pipeline.Hosting.TestSupport;

/// <summary>
/// A temp base directory, captured stdout/stderr, an in-memory environment (GEMINI_API_KEY = <see cref="SentinelKey"/>),
/// a fake signal source and, unless <see cref="UseRealPorts"/> is set, the <see cref="PipelineHarness"/> substitutes for
/// the store, the Clementine reader and the LLM gateway (injected through <see cref="ConCalRunEnvironment.ConfigureServices"/>).
/// </summary>
internal sealed class HostingFixture : IDisposable
{
    public const string SentinelKey = "SENTINEL-KEY-123";

    public const string ValidConfig =
        """
        {
          "Database": { "ClementineDbPath": "clementine.db", "OutputDbPath": "music_connections.db" },
          "Collections": { "PathMatchTokens": ["SXSW"], "CaseSensitive": false },
          "Filtering": { "VariousArtistsIgnoreList": ["VA", "Various Artists"] },
          "Llm": {
            "Model": "test-model",
            "CreditBatchSize": 2, "AlbumBatchSize": 2, "TrackBatchSize": 2,
            "MaxConcurrency": 1, "RequestTimeoutSeconds": 60, "MinDelayBetweenRequestsMs": 0,
            "MaxConsecutiveBatchFailures": 5,
            "Retry": { "MaxRetries": 1, "InitialBackoffMs": 1, "MaxBackoffMs": 2, "UseJitter": false }
          },
          "Normalization": { "RunPass2OnCompletion": true, "StripLeadingTheForMatching": false },
          "Logging": { "MinimumLevel": "Information", "ProgressReportEveryNBatches": 1 }
        }
        """;

    private readonly TempConfigDirectory _directory = new();

    public string BaseDirectory => _directory.Path;

    public StringWriter Stdout { get; } = new();

    public StringWriter Stderr { get; } = new();

    public Dictionary<string, string?> Variables { get; } =
        new(StringComparer.Ordinal) { [GeminiApiKeyGuard.EnvironmentVariableName] = SentinelKey };

    public FakeShutdownSignalSource Signals { get; } = new();

    public PipelineHarness Harness { get; } = new();

    public TimeProvider Time { get; set; } = TimeProvider.System;

    /// <summary>When true, no substitutes are injected: the real persistence and LLM registrations are used.</summary>
    public bool UseRealPorts { get; set; }

    /// <summary>Extra overrides applied after the port substitutes.</summary>
    public Action<IServiceCollection>? ExtraServices { get; set; }

    public string Out => Stdout.ToString();

    public string Err => Stderr.ToString();

    public int PortCallCount =>
        Harness.Store.ReceivedCalls().Count()
        + Harness.Reader.ReceivedCalls().Count()
        + Harness.Gateway.ReceivedCalls().Count();

    /// <summary>Every file (recursively) in the base directory, as names relative to it.</summary>
    public IReadOnlyList<string> FilesInBaseDirectory =>
        [.. Directory.EnumerateFiles(BaseDirectory, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(BaseDirectory, f))];

    public void WriteBase(string json) => _directory.WriteBase(json);

    public void WriteLocal(string json) => _directory.WriteLocal(json);

    public ConCalRunEnvironment CreateEnvironment() => new(
        BaseDirectory,
        Stdout,
        Stderr,
        new DictionaryEnvironment(Variables),
        Time,
        Signals,
        UseRealPorts ? ExtraServices : ApplyOverrides);

    public Task<int> RunAsync(params string[] args) => ConCalApplication.RunAsync(args, CreateEnvironment());

    public void Dispose()
    {
        Harness.Dispose();
        Stdout.Dispose();
        Stderr.Dispose();
        _directory.Dispose();
    }

    private void ApplyOverrides(IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton(Harness.Store));
        services.Replace(ServiceDescriptor.Singleton(Harness.Reader));
        services.Replace(ServiceDescriptor.Singleton(Harness.Gateway));
        ExtraServices?.Invoke(services);
    }

    private sealed class DictionaryEnvironment(IReadOnlyDictionary<string, string?> variables) : IEnvironmentVariableProvider
    {
        public string? GetEnvironmentVariable(string name) => variables.GetValueOrDefault(name);
    }
}
