using System.Text;
using ConCal.Configuration;
using ConCal.Llm;
using ConCal.Observability;
using ConCal.Persistence;
using ConCal.Pipeline;
using ConCal.Pipeline.Pass2;
using ConCal.Pipeline.Stages;
using ConCal.Pipeline.Startup;
using ConCal.Tests.Llm.TestSupport;
using ConCal.Tests.Observability.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Pipeline.Orchestration;

public sealed class ConCalPipelineServiceCollectionExtensionsTests
{
    private const string ValidJson = """
        {
          "Database": { "ClementineDbPath": "/data/clementine.db", "OutputDbPath": "/data/music_connections.db" },
          "Logging": { "MinimumLevel": "Warning", "ProgressReportEveryNBatches": 3 }
        }
        """;

    private const string InvalidJson = """
        {
          "Database": { "ClementineDbPath": "", "OutputDbPath": "/data/music_connections.db" },
          "Llm": { "RequestTimeoutSeconds": 601, "Model": "bad model!" }
        }
        """;

    private static readonly StartupContext Startup = new(["appsettings.json"]);

    private static IConfiguration Configuration(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return new ConfigurationBuilder().AddJsonStream(stream).Build();
    }

    private static ServiceCollection Compose(
        string json, TextWriter? stdout = null, TextWriter? stderr = null, Action<IServiceCollection>? before = null)
    {
        var environment = Substitute.For<IEnvironmentVariableProvider>();
        environment.GetEnvironmentVariable(GeminiApiKeyGuard.EnvironmentVariableName).Returns("test-key");

        var services = new ServiceCollection();
        before?.Invoke(services);
        services.AddSingleton<TimeProvider>(new ManualTimeProvider());
        services.AddConCalConfiguration(Configuration(json));
        services.AddSingleton(environment);
        services.AddSingleton<IGeminiApiKeyGuard, GeminiApiKeyGuard>();
        services.AddConCalPersistence();
        services.AddConCalLlm();
        services.AddConCalPipeline(stdout ?? new StringWriter(), stderr ?? new StringWriter(), Startup);
        return services;
    }

    private static ServiceProvider Build(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

    [Fact]
    public void ExtensionsType_IsPublicStatic()
    {
        var type = typeof(ConCalPipelineServiceCollectionExtensions);

        type.IsPublic.Should().BeTrue();
        (type.IsAbstract && type.IsSealed).Should().BeTrue();
    }

    [Fact]
    public void FullComposition_BuildsWithValidation_AndResolvesThePipelineGraph()
    {
        using var provider = Build(Compose(ValidJson));

        provider.GetRequiredService<IStartupValidator>().Validate();
        provider.GetRequiredService<ConCalPipeline>().Should().BeSameAs(provider.GetRequiredService<ConCalPipeline>());
        provider.GetRequiredService<StartupContext>().Should().BeSameAs(Startup);
        provider.GetRequiredService<CreditDecompositionStage>().Should().NotBeNull();
        provider.GetRequiredService<AlbumCuratorStage>().Should().NotBeNull();
        provider.GetRequiredService<TrackAssemblyStage>().Should().NotBeNull();
        provider.GetRequiredService<ArtistNormalizationPass>().Should().NotBeNull();
        provider.GetRequiredService<RunReportWriter>().Should().BeSameAs(provider.GetRequiredService<RunReportWriter>());
    }

    [Fact]
    public void Reporter_IsAConsoleReporter_UsingTheConfiguredMinimumLevelAndWriters()
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        using var provider = Build(Compose(ValidJson, stdout, stderr));

        var reporter = provider.GetRequiredService<IConCalReporter>();
        reporter.Write(ConCalLogLevel.Information, "hidden");
        reporter.Write(ConCalLogLevel.Warning, "shown");
        reporter.Write(ConCalLogLevel.Error, "failed");

        reporter.Should().BeOfType<ConsoleReporter>();
        stdout.ToString().Should().Be("[WRN] shown" + Environment.NewLine);
        stderr.ToString().Should().Be("[ERR] failed" + Environment.NewLine);
    }

    [Fact]
    public void RunReportWriter_UsesTheConfiguredProgressCadence()
    {
        var recorder = new RecordingReporter();
        using var provider = Build(Compose(ValidJson, before: s => s.AddSingleton<IConCalReporter>(recorder)));
        var writer = provider.GetRequiredService<RunReportWriter>();
        var telemetry = new ConCal.Observability.Reports.StageTelemetry(totalBatches: 6, itemsTotal: 6);
        var tracker = writer.CreateStageTracker(ConCal.Observability.Reports.PipelineStage.CreditDecomposition, telemetry, 0);

        for (var i = 0; i < 3; i++)
        {
            telemetry.RecordSuccess(0, 1);
            tracker.OnBatchCompleted();
        }

        recorder.Messages.Should().ContainSingle().Which.Should().Contain("batch 3/6");
    }

    [Fact]
    public void PreRegisteredReporter_WinsOverTheConsoleReporter()
    {
        var fake = new RecordingReporter();
        using var provider = Build(Compose(ValidJson, before: s => s.AddSingleton<IConCalReporter>(fake)));

        provider.GetRequiredService<IConCalReporter>().Should().BeSameAs(fake);
    }

    [Fact]
    public void StartupValidator_AggregatesPhase1AndRuntimeBoundsFailures_InOneException()
    {
        using var provider = Build(Compose(InvalidJson));

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        var failures = act.Should().Throw<OptionsValidationException>().Which.Failures;
        failures.Should().Contain("Database:ClementineDbPath must not be empty or whitespace.");
        failures.Should().Contain($"Llm:RequestTimeoutSeconds must be less than or equal to {ConCalRuntimeOptionsValidator.MaxRequestTimeoutSeconds}.");
        failures.Should().Contain("Llm:Model may only contain ASCII letters, digits, '.', '_' and '-'.");
    }

    [Fact]
    public void AddConCalPipeline_IsIdempotent_RegistersSingletonsOnce_AndTheRuntimeValidatorOnce()
    {
        var services = new ServiceCollection();

        services.AddConCalPipeline(TextWriter.Null, TextWriter.Null, Startup)
            .Should().BeSameAs(services);
        services.AddConCalPipeline(TextWriter.Null, TextWriter.Null, new StartupContext([]));

        foreach (var type in new[]
                 {
                     typeof(IConCalReporter), typeof(RunReportWriter), typeof(CreditDecompositionStage),
                     typeof(AlbumCuratorStage), typeof(TrackAssemblyStage), typeof(ArtistNormalizationPass),
                     typeof(ConCalPipeline), typeof(StartupContext),
                 })
        {
            services.Where(d => d.ServiceType == type).Should().ContainSingle()
                .Which.Lifetime.Should().Be(ServiceLifetime.Singleton);
        }

        services.Where(d => d.ServiceType == typeof(IValidateOptions<ConCalOptions>)).Should().ContainSingle()
            .Which.ImplementationType.Should().Be(typeof(ConCalRuntimeOptionsValidator));
        services.Should().NotContain(d => d.ServiceType == typeof(TimeProvider));
    }

    [Fact]
    public void AddConCalPipeline_NullArguments_Throw()
    {
        var services = new ServiceCollection();

        FluentActions.Invoking(() => ConCalPipelineServiceCollectionExtensions.AddConCalPipeline(null!, TextWriter.Null, TextWriter.Null, Startup))
            .Should().Throw<ArgumentNullException>().WithParameterName("services");
        FluentActions.Invoking(() => services.AddConCalPipeline(null!, TextWriter.Null, Startup))
            .Should().Throw<ArgumentNullException>().WithParameterName("stdout");
        FluentActions.Invoking(() => services.AddConCalPipeline(TextWriter.Null, null!, Startup))
            .Should().Throw<ArgumentNullException>().WithParameterName("stderr");
        FluentActions.Invoking(() => services.AddConCalPipeline(TextWriter.Null, TextWriter.Null, null!))
            .Should().Throw<ArgumentNullException>().WithParameterName("startup");
        services.Should().BeEmpty();
    }
}
