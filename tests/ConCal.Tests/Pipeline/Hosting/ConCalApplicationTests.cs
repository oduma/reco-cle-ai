using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Observability;
using ConCal.Pipeline;
using ConCal.Pipeline.Hosting;
using ConCal.Tests.Llm.TestSupport;
using ConCal.Tests.Pipeline.Hosting.TestSupport;
using ConCal.Tests.Pipeline.Orchestration.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConCal.Tests.Pipeline.Hosting;

public sealed class ConCalApplicationTests : IDisposable
{
    private const string ConfigFile = "appsettings.json";
    private const string LocalConfigFile = "appsettings.Local.json";

    private readonly HostingFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    // ---- Exit 2: arguments ------------------------------------------------------------------------------------

    [Theory]
    [InlineData("--anything")]
    [InlineData("")]
    public async Task AnyArgument_Returns2_WithUsage_AndLoadsOrRegistersNothing(string argument)
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        var configured = false;
        _fixture.ExtraServices = _ => configured = true;

        var exitCode = await _fixture.RunAsync(argument);

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be(ConCalApplication.UsageMessage + Environment.NewLine);
        ConCalApplication.UsageMessage.Should().Be(
            "ConCal takes no command-line arguments. It reads appsettings.json and the optional appsettings.Local.json next to the executable, and GEMINI_API_KEY from the environment.");
        _fixture.Out.Should().BeEmpty();
        configured.Should().BeFalse();
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertNoPortIoAndNoNewFiles(ConfigFile);
    }

    // ---- Exit 2: configuration loading ------------------------------------------------------------------------

    [Fact]
    public async Task MissingConfig_Returns2_WithLoaderMessage_AndNoIo()
    {
        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().StartWith("appsettings.json was not found next to the ConCal executable");
        _fixture.Err.TrimEnd().Split(Environment.NewLine).Should().ContainSingle();
        _fixture.Out.Should().BeEmpty();
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertNoPortIoAndNoNewFiles();
    }

    [Theory]
    [InlineData("{ \"Llm\": ", "appsettings.json is not valid JSON")]
    [InlineData("[1, 2, 3]", "appsettings.json must contain a JSON object at its root.")]
    public async Task MalformedOrNonObjectConfig_Returns2_WithLoaderMessage_AndNoIo(string json, string expected)
    {
        _fixture.WriteBase(json);

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().StartWith(expected);
        _fixture.Out.Should().BeEmpty();
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertNoPortIoAndNoNewFiles(ConfigFile);
    }

    // ---- Exit 2: options validation ---------------------------------------------------------------------------

    [Fact]
    public async Task Phase1AndRuntimeBoundsErrors_AreAllPrinted_OnePerLine_AndReturn2_WithNoIo()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.WriteLocal(
            """
            { "Llm": { "CreditBatchSize": 0, "RequestTimeoutSeconds": 601, "Retry": { "MaxRetries": 11 } } }
            """);

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        var lines = _fixture.Err.TrimEnd().Split(Environment.NewLine);
        lines.Should().HaveCount(3);
        lines.Should().ContainSingle(l => l.StartsWith("Llm:CreditBatchSize", StringComparison.Ordinal));
        lines.Should().ContainSingle(l => l.StartsWith("Llm:RequestTimeoutSeconds", StringComparison.Ordinal));
        lines.Should().ContainSingle(l => l.StartsWith("Llm:Retry:MaxRetries", StringComparison.Ordinal));
        _fixture.Out.Should().BeEmpty();
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertKeyNeverPrinted();
        AssertNoPortIoAndNoNewFiles(ConfigFile, LocalConfigFile);
    }

    [Fact]
    public async Task ValidationFailure_IsCheckedBeforeTheApiKey()
    {
        _fixture.Variables.Clear();
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.WriteLocal("""{ "Llm": { "MaxConcurrency": 0 } }""");

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().StartWith("Llm:MaxConcurrency");
        _fixture.Err.Should().NotContain("GEMINI_API_KEY");
    }

    [Fact]
    public async Task UnbindableValue_Returns2_WithAFixedMessage_ThatNeverEchoesTheValue_AndNoIo()
    {
        const string sentinelValue = "UNBINDABLE-SENTINEL-VALUE";
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.WriteLocal($$"""{ "Llm": { "MaxConcurrency": "{{sentinelValue}}\u001b[2J" } }""");

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be(ConCalApplication.UnbindableConfigurationMessage + Environment.NewLine);
        ConCalApplication.UnbindableConfigurationMessage.Should().Be(
            "Configuration could not be bound: a setting in appsettings.json / appsettings.Local.json has a value of the wrong type.");
        _fixture.Err.Should().NotContain(sentinelValue).And.NotContain("\u001b").And.NotContain("   at ");
        _fixture.Out.Should().NotContain(sentinelValue);
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertNoPortIoAndNoNewFiles(ConfigFile, LocalConfigFile);
    }

    // ---- Exit 2: API key --------------------------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MissingOrBlankApiKey_Returns2_WithTheConstantMessage_AndNoIo(string? key)
    {
        _fixture.Variables[GeminiApiKeyGuard.EnvironmentVariableName] = key;
        _fixture.WriteBase(HostingFixture.ValidConfig);

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be(new MissingGeminiApiKeyException().Message + Environment.NewLine);
        _fixture.Out.Should().BeEmpty();
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertNoPortIoAndNoNewFiles(ConfigFile);
    }

    [Fact]
    public async Task MissingApiKey_WithRealRegistrations_BuildsAndValidatesTheContainer_AndCreatesNoFiles()
    {
        _fixture.UseRealPorts = true;
        _fixture.Variables.Clear();
        _fixture.WriteBase(HostingFixture.ValidConfig);

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be(new MissingGeminiApiKeyException().Message + Environment.NewLine);
        _fixture.FilesInBaseDirectory.Should().BeEquivalentTo(ConfigFile);
    }

    // ---- Composition --------------------------------------------------------------------------------------------

    [Fact]
    public async Task Composition_RegistersEnvironmentServicesFirst_AndAppliesTheOverrideHookLast()
    {
        _fixture.UseRealPorts = true;
        _fixture.Variables.Clear();
        var clock = new ManualTimeProvider();
        _fixture.Time = clock;
        _fixture.WriteBase(HostingFixture.ValidConfig);
        List<ServiceDescriptor>? snapshot = null;
        var calls = 0;
        _fixture.ExtraServices = services =>
        {
            calls++;
            snapshot = [.. services];
        };

        await _fixture.RunAsync();

        calls.Should().Be(1);
        snapshot.Should().NotBeNull();
        snapshot![0].ServiceType.Should().Be<TimeProvider>();
        snapshot[0].ImplementationInstance.Should().BeSameAs(clock);
        snapshot.Should().ContainSingle(d => d.ServiceType == typeof(TimeProvider));
        snapshot[1].ServiceType.Should().Be<IEnvironmentVariableProvider>();
        snapshot[2].ServiceType.Should().Be<IGeminiApiKeyGuard>();
        snapshot[2].ImplementationType.Should().Be<GeminiApiKeyGuard>();
        snapshot.Should().Contain(d => d.ServiceType == typeof(ConCalPipeline));
        snapshot.Should().ContainSingle(d => d.ServiceType == typeof(StartupContext))
            .Which.ImplementationInstance.Should().BeOfType<StartupContext>()
            .Which.LoadedConfigFiles.Should().Equal(ConfigFile);
    }

    // ---- Running the pipeline ---------------------------------------------------------------------------------

    [Fact]
    public async Task ValidStartup_RunsThePipeline_RegistersSignalsOnce_AndReturnsItsExitCode()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.WriteLocal("{}");
        _fixture.Harness.Library.Add(PipelineHarness.Song("a.mp3", artist: "Artist", album: "Album", title: "Song"));

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.Success);
        _fixture.Out.Should().Contain(LocalConfigFile);
        _fixture.Err.Should().BeEmpty();
        _fixture.Signals.RegisterCount.Should().Be(1);
        _fixture.Signals.DisposeCount.Should().Be(1);
        _fixture.Harness.Gateway.ReceivedCalls().Should().NotBeEmpty();
        AssertKeyNeverPrinted();
    }

    [Fact]
    public async Task RealRegistrations_WithAMissingClementineLibrary_Return1_WithoutCreatingTheOutputDatabase()
    {
        _fixture.UseRealPorts = true;
        _fixture.WriteBase(HostingFixture.ValidConfig);

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.RuntimeFailure);
        _fixture.Err.Should().Contain("Could not open the Clementine library");
        _fixture.FilesInBaseDirectory.Should().BeEquivalentTo(ConfigFile);
        AssertKeyNeverPrinted();
    }

    [Fact]
    public async Task SignalDuringTheRun_CancelsThePipeline_Returns130_AndASecondSignalIsNotCancelled()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        bool? secondSignal = null;
        _fixture.Harness.Reader.ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(ci =>
        {
            _fixture.Signals.Raise().Should().BeTrue();
            secondSignal = _fixture.Signals.Raise();
            return Task.FromCanceled<IReadOnlyList<ClementineSong>>(ci.Arg<CancellationToken>());
        });

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.Cancelled);
        secondSignal.Should().BeFalse();
        _fixture.Out.Should().Contain(ShutdownCoordinator.ShutdownNotice);
        _fixture.Signals.DisposeCount.Should().Be(1);
    }

    // ---- Unexpected failures ----------------------------------------------------------------------------------

    [Fact]
    public async Task UnexpectedException_Returns1_WithOneSanitizedLine_AndNoStackOrInnerDetail()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.Harness.Store.InitializeAsync(Arg.Any<CancellationToken>()).Returns(
            Task.FromException(new InvalidOperationException(
                "boom\u001b[2J", new InvalidOperationException("INNER-DETAIL"))));

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.RuntimeFailure);
        _fixture.Err.Should().Be("ConCal failed: InvalidOperationException: boom" + Environment.NewLine);
        _fixture.Err.Should().NotContain("   at ").And.NotContain("INNER-DETAIL").And.NotContain("\u001b");
        _fixture.Signals.DisposeCount.Should().Be(1);
        AssertKeyNeverPrinted();
    }

    [Fact]
    public async Task UnexpectedException_MessageIsTruncatedTo500Characters()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.Harness.Store.InitializeAsync(Arg.Any<CancellationToken>()).Returns(
            Task.FromException(new InvalidOperationException(new string('x', 800))));

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.RuntimeFailure);
        _fixture.Err.Should().Be(
            "ConCal failed: InvalidOperationException: " + new string('x', 497) + "..." + Environment.NewLine);
    }

    [Fact]
    public async Task OperationCanceled_WithoutAShutdownRequest_IsAnUnexpectedFailure_Returns1()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.Harness.Reader.ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(
            Task.FromException<IReadOnlyList<ClementineSong>>(new OperationCanceledException("stray")));

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.RuntimeFailure);
        _fixture.Err.Should().Be("ConCal failed: OperationCanceledException: stray" + Environment.NewLine);
    }

    [Fact]
    public async Task OperationCanceled_LeakingWhileShutdownIsRequested_Returns130()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        var reporter = Substitute.For<IConCalReporter>();
        reporter.IsEnabled(default).ReturnsForAnyArgs(true);
        reporter.WhenForAnyArgs(r => r.Write(default, default!)).Do(_ => throw new OperationCanceledException());
        _fixture.ExtraServices = services => services.Replace(ServiceDescriptor.Singleton(reporter));
        _fixture.Harness.Reader.ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(ci =>
        {
            _fixture.Signals.Raise();
            return Task.FromCanceled<IReadOnlyList<ClementineSong>>(ci.Arg<CancellationToken>());
        });

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.Cancelled);
        _fixture.Err.Should().BeEmpty();
        reporter.ReceivedWithAnyArgs().Write(default, default!);
    }

    // ---- Unexpected failures outside the pipeline run ---------------------------------------------------------

    [Fact]
    public async Task ThrowingServiceRegistration_Returns2_WithOneSanitizedLine_AndNoStack()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.ExtraServices = _ => throw new InvalidOperationException(
            "hook\u001b[2J" + new string('x', 800), new InvalidOperationException("INNER-DETAIL"));

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be(
            "ConCal failed: InvalidOperationException: hook" + new string('x', 493) + "..." + Environment.NewLine);
        _fixture.Err.Should().NotContain("   at ").And.NotContain("INNER-DETAIL").And.NotContain("\u001b");
        _fixture.Out.Should().BeEmpty();
        _fixture.Signals.RegisterCount.Should().Be(0);
        AssertNoPortIoAndNoNewFiles(ConfigFile);
    }

    [Fact]
    public async Task ThrowingSignalRegistration_Returns2_WithOneSanitizedLine_AndNeverRunsThePipeline()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        var signals = Substitute.For<IShutdownSignalSource>();
        signals.Register(Arg.Any<Func<bool>>()).Returns(_ => throw new PlatformNotSupportedException("no signals"));

        var exitCode = await ConCalApplication.RunAsync([], _fixture.CreateEnvironment() with { ShutdownSignals = signals });

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be("ConCal failed: PlatformNotSupportedException: no signals" + Environment.NewLine);
        _fixture.Err.Should().NotContain("   at ");
        AssertNoPortIoAndNoNewFiles(ConfigFile);
    }

    [Fact]
    public async Task ThrowingProviderDisposal_Returns2_WithOneSanitizedLine_AndNoStack()
    {
        _fixture.WriteBase(HostingFixture.ValidConfig);
        _fixture.ExtraServices = services => services.Replace(
            ServiceDescriptor.Singleton<IGeminiApiKeyGuard, KeylessGuardWithThrowingDisposal>());

        var exitCode = await _fixture.RunAsync();

        exitCode.Should().Be(ExitCodes.StartupFailure);
        _fixture.Err.Should().Be(
            new MissingGeminiApiKeyException().Message + Environment.NewLine
            + "ConCal failed: InvalidOperationException: dispose failed" + Environment.NewLine);
        _fixture.Err.Should().NotContain("   at ");
        AssertNoPortIoAndNoNewFiles(ConfigFile);
    }

    private sealed class KeylessGuardWithThrowingDisposal : IGeminiApiKeyGuard, IAsyncDisposable
    {
        public string GetRequiredApiKey() => throw new MissingGeminiApiKeyException();

        public ValueTask DisposeAsync() => throw new InvalidOperationException("dispose failed");
    }

    // ---- Argument guards --------------------------------------------------------------------------------------

    [Fact]
    public async Task RunAsync_RejectsNullArguments()
    {
        var nullArgs = () => ConCalApplication.RunAsync(null!, _fixture.CreateEnvironment());
        var nullEnv = () => ConCalApplication.RunAsync([], null!);

        await nullArgs.Should().ThrowAsync<ArgumentNullException>().WithParameterName("args");
        await nullEnv.Should().ThrowAsync<ArgumentNullException>().WithParameterName("env");
    }

    private void AssertNoPortIoAndNoNewFiles(params string[] expectedFiles)
    {
        _fixture.PortCallCount.Should().Be(0);
        _fixture.FilesInBaseDirectory.Should().BeEquivalentTo(expectedFiles);
        AssertKeyNeverPrinted();
    }

    private void AssertKeyNeverPrinted()
    {
        _fixture.Out.Should().NotContain(HostingFixture.SentinelKey);
        _fixture.Err.Should().NotContain(HostingFixture.SentinelKey);
    }
}
