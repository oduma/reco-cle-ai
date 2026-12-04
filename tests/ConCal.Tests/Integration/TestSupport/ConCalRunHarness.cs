using System.Security.Cryptography;
using System.Text.Json.Nodes;
using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Pipeline.Hosting;
using ConCal.Tests.Llm.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConCal.Tests.Integration.TestSupport;

/// <summary>What one <see cref="ConCalApplication.RunAsync"/> call produced.</summary>
internal sealed record RunOutput(int ExitCode, string Stdout, string Stderr)
{
    public IReadOnlyList<string> StdoutLines => SplitLines(Stdout);

    public IReadOnlyList<string> StderrLines => SplitLines(Stderr);

    private static string[] SplitLines(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>
/// End-to-end harness: a unique temp base directory holding <c>appsettings.json</c> (and optionally
/// <c>appsettings.Local.json</c>) whose <c>ClementineDbPath</c> points at a real <see cref="FakeClementineDatabase"/>
/// and whose <c>OutputDbPath</c> is the <b>relative</b> <c>./music_connections.db</c>, resolved against the base
/// directory. Each run gets fresh stdout/stderr writers, the in-memory environment (<see cref="SentinelKey"/>), a
/// <see cref="ManualTimeProvider"/>, the <see cref="ManualShutdownSignalSource"/> and the current
/// <see cref="Gateway"/>, swapped in through <see cref="ConCalRunEnvironment.ConfigureServices"/>.
/// </summary>
internal sealed class ConCalRunHarness : IDisposable
{
    public const string SentinelKey = "SENTINEL-KEY-123";
    public const string OutputDbFileName = "music_connections.db";

    private static readonly string[] Sentinels = [SentinelKey, ScriptedLlmGateway.SentinelInner, ScriptedLlmGateway.SentinelPrompt];

    private readonly List<RunOutput> _runs = [];
    private bool _disposed;

    public ConCalRunHarness()
    {
        BaseDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "concal-int-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(BaseDirectory);
        Gateway = new ScriptedLlmGateway();
        WriteSettings();
    }

    public string BaseDirectory { get; }

    public FakeClementineDatabase Clementine { get; } = new();

    public string OutputDbPath => System.IO.Path.Combine(BaseDirectory, OutputDbFileName);

    public OutputDbAssertions Output => new(OutputDbPath);

    public ManualTimeProvider Time { get; } = new();

    public ManualShutdownSignalSource Signals { get; } = new();

    /// <summary>The gateway injected into the next run; replace it to start a run with a fresh script.</summary>
    public ScriptedLlmGateway Gateway { get; set; }

    public IReadOnlyList<RunOutput> Runs => _runs;

    /// <summary>Every file under the base directory, relative to it.</summary>
    public IReadOnlyList<string> FilesInBaseDirectory =>
        [.. Directory.EnumerateFiles(BaseDirectory, "*", SearchOption.AllDirectories)
            .Select(file => System.IO.Path.GetRelativePath(BaseDirectory, file))];

    /// <summary>
    /// The committed-style defaults, tuned for deterministic tests: sequential batches, no throttling delay, tiny
    /// retry bounds. <paramref name="edit"/> may change anything before it is written.
    /// </summary>
    public void WriteSettings(Action<JsonObject>? edit = null)
    {
        var settings = new JsonObject
        {
            ["Database"] = new JsonObject
            {
                ["ClementineDbPath"] = Clementine.FilePath,
                ["OutputDbPath"] = "./" + OutputDbFileName,
            },
            ["Collections"] = new JsonObject
            {
                ["PathMatchTokens"] = new JsonArray("Pop-Compilations", "SXSW", "Late Night Tales"),
                ["CaseSensitive"] = false,
            },
            ["Filtering"] = new JsonObject
            {
                ["VariousArtistsIgnoreList"] =
                    new JsonArray("VA", "V.A.", "Various", "Various Artists", "Various Artist", "Compilation"),
            },
            ["Llm"] = new JsonObject
            {
                ["Model"] = "test-model",
                ["CreditBatchSize"] = 100,
                ["AlbumBatchSize"] = 100,
                ["TrackBatchSize"] = 50,
                ["MaxConcurrency"] = 1,
                ["RequestTimeoutSeconds"] = 60,
                ["MinDelayBetweenRequestsMs"] = 0,
                ["MaxConsecutiveBatchFailures"] = 5,
                ["Retry"] = new JsonObject
                {
                    ["MaxRetries"] = 1,
                    ["InitialBackoffMs"] = 1,
                    ["MaxBackoffMs"] = 2,
                    ["UseJitter"] = false,
                },
            },
            ["Normalization"] = new JsonObject
            {
                ["RunPass2OnCompletion"] = true,
                ["StripLeadingTheForMatching"] = false,
            },
            ["Logging"] = new JsonObject
            {
                ["MinimumLevel"] = "Information",
                ["ProgressReportEveryNBatches"] = 1,
            },
        };
        edit?.Invoke(settings);
        File.WriteAllText(System.IO.Path.Combine(BaseDirectory, "appsettings.json"), settings.ToJsonString());
    }

    /// <summary>Convenience: overrides <c>Llm</c> values (batch sizes, concurrency, breaker threshold).</summary>
    public void WriteLlmSettings(params (string Key, int Value)[] overrides) =>
        WriteSettings(settings =>
        {
            foreach (var (key, value) in overrides)
            {
                settings["Llm"]![key] = value;
            }
        });

    public void WriteLocalSettings(string json) =>
        File.WriteAllText(System.IO.Path.Combine(BaseDirectory, "appsettings.Local.json"), json);

    /// <summary>Adds a Clementine row (NULLs allowed, stored as SQL NULL).</summary>
    public void AddSong(string filename, string? title, string? artist, string? albumArtist = "", string? album = "", string? composer = "") =>
        Clementine.AddSong(filename, title, artist, albumArtist, album, composer);

    public async Task<RunOutput> RunAsync()
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var gateway = Gateway;
        gateway.StdoutSnapshot = () => stdout.ToString();

        var environment = new ConCalRunEnvironment(
            BaseDirectory,
            stdout,
            stderr,
            new SentinelEnvironment(),
            Time,
            Signals,
            services => services.Replace(ServiceDescriptor.Singleton<IConCalLlmGateway>(gateway)));

        var exitCode = await ConCalApplication.RunAsync([], environment);
        var output = new RunOutput(exitCode, stdout.ToString(), stderr.ToString());
        lock (_runs)
        {
            _runs.Add(output);
        }

        return output;
    }

    /// <summary>Starts a run on the thread pool (for runs that a test interrupts with <see cref="Signals"/>).</summary>
    public Task<RunOutput> StartRun() => Task.Run(RunAsync);

    /// <summary>AC-11: no run's stdout or stderr ever carries the API key or LLM inner/prompt detail.</summary>
    public void AssertNoSentinels()
    {
        List<RunOutput> runs;
        lock (_runs)
        {
            runs = [.. _runs];
        }

        runs.Should().NotBeEmpty();
        foreach (var run in runs)
        {
            foreach (var sentinel in Sentinels)
            {
                run.Stdout.Should().NotContain(sentinel);
                run.Stderr.Should().NotContain(sentinel);
            }
        }
    }

    /// <summary>SHA-256 and last write time of <c>clementine.db</c>; pools are cleared first.</summary>
    public (string Sha256, DateTime LastWriteTimeUtc) ClementineFingerprint()
    {
        SqliteConnection.ClearAllPools();
        var bytes = File.ReadAllBytes(Clementine.FilePath);
        return (Convert.ToHexString(SHA256.HashData(bytes)), File.GetLastWriteTimeUtc(Clementine.FilePath));
    }

    public IReadOnlyList<string> ClementineSidecars() =>
        [.. new[] { "-wal", "-shm", "-journal" }
            .Select(suffix => Clementine.FilePath + suffix)
            .Where(File.Exists)];

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SqliteConnection.ClearAllPools();
        Clementine.Dispose();
        if (Directory.Exists(BaseDirectory))
        {
            Directory.Delete(BaseDirectory, recursive: true);
        }
    }

    /// <summary>Only GEMINI_API_KEY is set, to the sentinel; nothing reads the real process environment.</summary>
    private sealed class SentinelEnvironment : IEnvironmentVariableProvider
    {
        public string? GetEnvironmentVariable(string name) =>
            name == GeminiApiKeyGuard.EnvironmentVariableName ? SentinelKey : null;
    }
}

/// <summary>Text helpers for asserting report lines.</summary>
internal static class ReportText
{
    public static string Info(string message) => "[INF] " + message;

    public static string Warn(string message) => "[WRN] " + message;

    public static string Error(string message) => "[ERR] " + message;

    public static string Critical(string message) => "[CRT] " + message;

    /// <summary>True when <paramref name="text"/> holds no C0 control (other than CR/LF), ESC, BEL or BiDi control.</summary>
    public static bool IsTerminalSafe(string text)
    {
        foreach (var c in text.Replace(Environment.NewLine, "\n", StringComparison.Ordinal))
        {
            if (c == '\n')
            {
                continue;
            }

            if (char.IsControl(c) || c is >= '‪' and <= '‮' || c is >= '⁦' and <= '⁩' || c is '‎' or '‏')
            {
                return false;
            }
        }

        return true;
    }
}
