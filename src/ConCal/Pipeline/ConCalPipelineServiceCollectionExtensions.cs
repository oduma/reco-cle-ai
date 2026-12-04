using ConCal.Configuration;
using ConCal.Observability;
using ConCal.Pipeline.Pass2;
using ConCal.Pipeline.Stages;
using ConCal.Pipeline.Startup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ConCal.Pipeline;

/// <summary>DI registration for the ConCal run orchestrator (Epic #97).</summary>
public static class ConCalPipelineServiceCollectionExtensions
{
    /// <summary>
    /// Registers the runtime options validator (aggregated with Phase 1's by <see cref="IStartupValidator"/>), a lazily
    /// created <see cref="ConsoleReporter"/> over <paramref name="stdout"/>/<paramref name="stderr"/>, the report
    /// writer, the three Pass 1 stages, Pass 2, the pipeline and <paramref name="startup"/>, all as TryAdd singletons.
    /// Requires <c>AddConCalConfiguration</c>, <c>AddConCalPersistence</c>, <c>AddConCalLlm</c> and a
    /// <see cref="TimeProvider"/> registered by the composition root.
    /// </summary>
    public static IServiceCollection AddConCalPipeline(
        this IServiceCollection services, TextWriter stdout, TextWriter stderr, StartupContext startup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);
        ArgumentNullException.ThrowIfNull(startup);

        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ConCalOptions>, ConCalRuntimeOptionsValidator>());
        services.TryAddSingleton<IConCalReporter>(sp => new ConsoleReporter(
            stdout,
            stderr,
            ConCalLogLevelParser.Parse(Options(sp).Logging.MinimumLevel)));
        services.TryAddSingleton(sp => new RunReportWriter(
            sp.GetRequiredService<IConCalReporter>(),
            new ProgressFormatter(),
            sp.GetRequiredService<TimeProvider>(),
            Options(sp).Logging.ProgressReportEveryNBatches));
        services.TryAddSingleton<CreditDecompositionStage>();
        services.TryAddSingleton<AlbumCuratorStage>();
        services.TryAddSingleton<TrackAssemblyStage>();
        services.TryAddSingleton<ArtistNormalizationPass>();
        services.TryAddSingleton<ConCalPipeline>();
        services.TryAddSingleton(startup);
        return services;
    }

    private static ConCalOptions Options(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<ConCalOptions>>().Value;
}
