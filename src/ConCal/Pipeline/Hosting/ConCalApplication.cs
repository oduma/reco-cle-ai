using ConCal.Configuration;
using ConCal.Llm;
using ConCal.Observability;
using ConCal.Persistence;
using ConCal.Pipeline.Startup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConCal.Pipeline.Hosting;

/// <summary>
/// The composition root behind <see cref="Program.Main"/>: reject arguments, load the layered configuration, build
/// a validated container, fail fast on invalid options or a missing API key (before any DB or LLM I/O), then run
/// the pipeline with graceful Ctrl+C/SIGTERM shutdown and map the result to a deterministic exit code.
/// </summary>
internal static class ConCalApplication
{
    public const string UsageMessage =
        "ConCal takes no command-line arguments. It reads appsettings.json and the optional appsettings.Local.json next to the executable, and GEMINI_API_KEY from the environment.";

    public const string UnbindableConfigurationMessage =
        "Configuration could not be bound: a setting in appsettings.json / appsettings.Local.json has a value of the wrong type.";

    private const int MaxMessageLength = 500;

    public static async Task<int> RunAsync(string[] args, ConCalRunEnvironment env)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(env);

        if (args.Length > 0)
        {
            env.Stderr.WriteLine(UsageMessage);
            return ExitCodes.StartupFailure;
        }

        LoadedConfiguration loaded;
        try
        {
            loaded = LayeredJsonConfigurationLoader.Load(env.BaseDirectory);
        }
        catch (ConfigurationLoadException ex)
        {
            env.Stderr.WriteLine(ex.Message);
            return ExitCodes.StartupFailure;
        }

        try
        {
            return await RunLoadedAsync(env, loaded).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Anything outside the pipeline run itself (container build, signal wiring, teardown): one safe line, no stack.
            WriteFailure(env.Stderr, ex);
            return ExitCodes.StartupFailure;
        }
    }

    private static async Task<int> RunLoadedAsync(ConCalRunEnvironment env, LoadedConfiguration loaded)
    {
        await using var provider = BuildServiceProvider(env, loaded);
        if (!PassesStartupGuards(provider, env.Stderr))
        {
            return ExitCodes.StartupFailure;
        }

        using var coordinator = new ShutdownCoordinator(env.Stdout);
        using var registration = env.ShutdownSignals.Register(coordinator.OnSignal);
        try
        {
            var result = await provider.GetRequiredService<ConCalPipeline>().RunAsync(coordinator.Token).ConfigureAwait(false);
            return result.ExitCode;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !coordinator.Token.IsCancellationRequested)
        {
            WriteFailure(env.Stderr, ex);
            return ExitCodes.RuntimeFailure;
        }
        catch (OperationCanceledException)
        {
            // Defensive: the pipeline maps user cancellation itself; an OCE that still escapes is a requested shutdown.
            return ExitCodes.Cancelled;
        }
    }

    /// <summary>Type name plus the sanitized, truncated message only — never the stack trace or inner exceptions.</summary>
    private static void WriteFailure(TextWriter stderr, Exception ex) =>
        stderr.WriteLine($"ConCal failed: {ex.GetType().Name}: {ConsoleTextSanitizer.Sanitize(ex.Message, MaxMessageLength)}");

    private static ServiceProvider BuildServiceProvider(ConCalRunEnvironment env, LoadedConfiguration loaded)
    {
        var services = new ServiceCollection();
        services.AddSingleton(env.TimeProvider);
        services.AddSingleton(env.Environment);
        services.AddSingleton<IGeminiApiKeyGuard, GeminiApiKeyGuard>();
        services.AddConCalConfiguration(loaded.Configuration);
        services.AddConCalPersistence();
        services.AddConCalLlm();
        services.AddConCalPipeline(env.Stdout, env.Stderr, new StartupContext(loaded.LoadedFiles));
        env.ConfigureServices?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>Options validation, then the API-key guard. Writes every problem to stderr; no DB or LLM I/O.</summary>
    private static bool PassesStartupGuards(IServiceProvider provider, TextWriter stderr)
    {
        try
        {
            provider.GetRequiredService<IStartupValidator>().Validate();
        }
        catch (OptionsValidationException ex)
        {
            foreach (var failure in ex.Failures)
            {
                stderr.WriteLine(ConsoleTextSanitizer.Sanitize(failure));
            }

            return false;
        }
        catch (InvalidOperationException)
        {
            // The configuration binder throws this for a value that cannot be converted (e.g. text for a number).
            // Its message quotes the raw value, so a fixed message is printed instead.
            stderr.WriteLine(UnbindableConfigurationMessage);
            return false;
        }

        try
        {
            // The key is discarded immediately: it is never stored, logged or written anywhere.
            _ = provider.GetRequiredService<IGeminiApiKeyGuard>().GetRequiredApiKey();
        }
        catch (MissingGeminiApiKeyException ex)
        {
            stderr.WriteLine(ex.Message);
            return false;
        }

        return true;
    }
}
