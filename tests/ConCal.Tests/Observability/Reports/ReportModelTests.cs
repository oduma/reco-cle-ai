using ConCal.Observability.Reports;

namespace ConCal.Tests.Observability.Reports;

public sealed class ReportModelTests
{
    [Theory]
    [InlineData(nameof(PipelineStage.CreditDecomposition), "Stage 1A (credits)")]
    [InlineData(nameof(PipelineStage.AlbumCurators), "Stage 1B (albums)")]
    [InlineData(nameof(PipelineStage.TrackAssembly), "Stage 1C (tracks)")]
    public void DisplayName_ReturnsPrdLabel(string stageName, string expected)
    {
        Enum.Parse<PipelineStage>(stageName).DisplayName().Should().Be(expected);
    }

    [Fact]
    public void DisplayName_UndefinedStage_Throws()
    {
        var act = () => ((PipelineStage)99).DisplayName();

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FinalRunReport_SumsTotalsAcrossStages()
    {
        var report = ReportSamples.FinalReport(RunOutcome.Completed, Pass2Status.Completed);

        report.TotalRequests.Should().Be(55);
        report.TotalRetries.Should().Be(5);
        report.TotalFailedBatches.Should().Be(3);
    }
}
