using ConCal.Observability.Reports;
using ConCal.Pipeline;

namespace ConCal.Tests.Pipeline.Orchestration;

public sealed class RunContractsTests
{
    [Fact]
    public void ExitCodes_HaveTheDocumentedValues()
    {
        ExitCodes.Success.Should().Be(0);
        ExitCodes.RuntimeFailure.Should().Be(1);
        ExitCodes.StartupFailure.Should().Be(2);
        ExitCodes.Cancelled.Should().Be(130);
        (typeof(ExitCodes).IsAbstract && typeof(ExitCodes).IsSealed).Should().BeTrue();
    }

    [Fact]
    public void RunResult_IsAValueRecord()
    {
        var result = new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled);

        result.Outcome.Should().Be(RunOutcome.CancelledByUser);
        result.ExitCode.Should().Be(130);
        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, 130));
        result.Should().NotBe(new RunResult(RunOutcome.Completed, 130));
    }

    [Fact]
    public void StartupContext_CarriesTheLoadedConfigFiles()
    {
        List<string> files = ["appsettings.json", "appsettings.local.json"];

        var context = new StartupContext(files);

        context.LoadedConfigFiles.Should().BeSameAs(files);
        context.Should().Be(new StartupContext(files));
    }
}
