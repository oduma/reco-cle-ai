using ConCal.Abstractions;
using ConCal.Observability.Reports;
using ConCal.Pipeline.Execution;
using ConCal.Pipeline.Stages;

namespace ConCal.Tests.Pipeline.Stages;

public sealed class StageFailureMessagesTests
{
    [Theory]
    [InlineData(nameof(PipelineStage.CreditDecomposition), "Stage 1A (credits) batch 2/3 failed (HTTP 503, transient=true, retries=3): Service unavailable. Affected credits: a, b")]
    [InlineData(nameof(PipelineStage.AlbumCurators), "Stage 1B (albums) batch 2/3 failed (HTTP 503, transient=true, retries=3): Service unavailable. Affected albums: a, b")]
    [InlineData(nameof(PipelineStage.TrackAssembly), "Stage 1C (tracks) batch 2/3 failed (HTTP 503, transient=true, retries=3): Service unavailable. Affected tracks: a, b")]
    public void BatchFailed_FormatsEveryStage(string stageName, string expected)
    {
        var ex = new LlmBatchException("Service unavailable", isTransient: true, retryCount: 3, httpStatusCode: 503);

        StageFailureMessages.BatchFailed(Enum.Parse<PipelineStage>(stageName), 2, 3, ex, ["a", "b"]).Should().Be(expected);
    }

    [Fact]
    public void BatchFailed_NullStatusPrintsNotApplicableAndNonTransientPrintsFalse()
    {
        var ex = new LlmBatchException("bad request", isTransient: false, retryCount: 0);

        StageFailureMessages.BatchFailed(PipelineStage.CreditDecomposition, 1, 1, ex, ["k"])
            .Should().Be("Stage 1A (credits) batch 1/1 failed (HTTP n/a, transient=false, retries=0): bad request. Affected credits: k");
    }

    [Fact]
    public void BatchFailed_SanitizesAndTruncatesMessageAndKeys_AndNeverReadsInnerException()
    {
        var message = "\u001b[31mred\u001b[0m ‮evil" + new string('x', 400);
        var ex = new LlmBatchException(message, true, 1, 500, new Exception("SENTINEL-INNER"));
        var keys = Enumerable.Range(1, 25).Select(i => "key\u001b[1m" + i).Append(new string('y', 200));

        var text = StageFailureMessages.BatchFailed(PipelineStage.AlbumCurators, 1, 1, ex, keys);

        text.Should().NotContain("\u001b").And.NotContain("‮").And.NotContain("SENTINEL-INNER");
        text.Should().Contain("): red evil" + new string('x', 289) + "... Affected albums:");
        text.Should().NotContain("....");
        text.Should().Contain("Affected albums: key1, key2,").And.EndWith("key20, ... (+6 more)");
    }

    [Theory]
    [InlineData("DecomposeCredits failed after 0 retries: HTTP 403.", "DecomposeCredits failed after 0 retries: HTTP 403. Affected")]
    [InlineData("HTTP 403.", "HTTP 403. Affected")]
    [InlineData("DecomposeCredits failed after 0 retries: HTTP 403 (PERMISSION_DENIED): Your API key was reported as leaked. Please use another API key.",
        "DecomposeCredits failed after 0 retries: HTTP 403 (PERMISSION_DENIED): Your API key was reported as leaked. Please use another API key. Affected")]
    [InlineData("no punctuation", "no punctuation. Affected")]
    [InlineData("ellipsis...", "ellipsis... Affected")]
    public void BatchFailed_NeverDoublesThePeriod(string message, string expectedFragment)
    {
        var ex = new LlmBatchException(message, isTransient: false, retryCount: 0, httpStatusCode: 403);

        var text = StageFailureMessages.BatchFailed(PipelineStage.CreditDecomposition, 1, 10, ex, ["k"]);

        text.Should().Contain("): " + expectedFragment).And.NotContain("....").And.NotContain(". . Affected");
    }

    [Fact]
    public void BatchFailed_LiveForbiddenExample_MatchesSpec()
    {
        var ex = new LlmBatchException(
            "DecomposeCredits failed after 0 retries: HTTP 403 (PERMISSION_DENIED): Your API key was reported as leaked. Please use another API key.",
            isTransient: false, retryCount: 0, httpStatusCode: 403);

        StageFailureMessages.BatchFailed(PipelineStage.CreditDecomposition, 1, 10, ex, ["a"]).Should().Be(
            "Stage 1A (credits) batch 1/10 failed (HTTP 403, transient=false, retries=0): DecomposeCredits failed after 0 retries: "
            + "HTTP 403 (PERMISSION_DENIED): Your API key was reported as leaked. Please use another API key. Affected credits: a");
    }

    [Fact]
    public void CircuitBreakerTripped_FormatsCountAndThreshold() =>
        StageFailureMessages.CircuitBreakerTripped(2, 2).Should().Be(
            "Circuit breaker tripped after 2 consecutive failed batches (threshold 2); no further batches will be started.");

    [Theory]
    [InlineData(nameof(PipelineStage.CreditDecomposition), "Stage 1A (credits) batch 1/4: no LLM result for 2 of 5 credits; left unresolved: a, b")]
    [InlineData(nameof(PipelineStage.AlbumCurators), "Stage 1B (albums) batch 1/4: no LLM result for 2 of 5 albums; left unresolved: a, b")]
    [InlineData(nameof(PipelineStage.TrackAssembly), "Stage 1C (tracks) batch 1/4: no LLM result for 2 of 5 tracks; left unresolved: a, b")]
    public void ResultsOmitted_FormatsEveryStage(string stageName, string expected) =>
        StageFailureMessages.ResultsOmitted(Enum.Parse<PipelineStage>(stageName), 1, 4, 5, ["a", "b"]).Should().Be(expected);

    [Fact]
    public void ResultsOmitted_SanitizesKeys() =>
        StageFailureMessages.ResultsOmitted(PipelineStage.TrackAssembly, 1, 1, 1, ["fi\u001b[2Jle‮.mp3"])
            .Should().EndWith("left unresolved: file.mp3");

    [Theory]
    [InlineData(nameof(PipelineStage.CreditDecomposition), "Stage 1A: nothing to resolve (all 7 credits cached)")]
    [InlineData(nameof(PipelineStage.AlbumCurators), "Stage 1B: nothing to resolve (all 7 albums cached)")]
    public void NothingToResolve_FormatsStage(string stageName, string expected) =>
        StageFailureMessages.NothingToResolve(Enum.Parse<PipelineStage>(stageName), 7).Should().Be(expected);

    [Fact]
    public void NoEligibleTracks_HasFixedText() =>
        StageFailureMessages.NoEligibleTracks.Should().Be("Stage 1C: nothing to commit (no eligible tracks)");

    [Fact]
    public void HaltReason_ShutdownWins()
    {
        using var shutdown = new CancellationTokenSource();
        using var state = new PipelineRunState(shutdown.Token, 1);
        state.RecordBatchFailure();
        shutdown.Cancel();

        StageFailureMessages.HaltReason(state).Should().Be("cancelled by user");
    }

    [Fact]
    public void HaltReason_CircuitBreaker()
    {
        using var state = new PipelineRunState(CancellationToken.None, 1);
        state.RecordBatchFailure();

        StageFailureMessages.HaltReason(state).Should().Be("halted by circuit breaker");
    }

    [Fact]
    public void HaltReason_FatalError()
    {
        using var state = new PipelineRunState(CancellationToken.None, 5);
        state.RecordFatalBatchFailure();

        StageFailureMessages.HaltReason(state).Should().Be("halted by fatal LLM error");
    }

    [Fact]
    public void HaltReason_ShutdownWinsOverFatalError()
    {
        using var shutdown = new CancellationTokenSource();
        using var state = new PipelineRunState(shutdown.Token, 5);
        state.RecordFatalBatchFailure();
        shutdown.Cancel();

        StageFailureMessages.HaltReason(state).Should().Be("cancelled by user");
    }

    [Theory]
    [InlineData(401, "Run halted immediately on fatal HTTP 401 (authentication/permission error); check GEMINI_API_KEY and Gemini API access before retrying. No further batches will be started.")]
    [InlineData(403, "Run halted immediately on fatal HTTP 403 (authentication/permission error); check GEMINI_API_KEY and Gemini API access before retrying. No further batches will be started.")]
    [InlineData(404, "Run halted immediately on fatal HTTP 404 (model/endpoint not found); verify Llm:Model in configuration before retrying. No further batches will be started.")]
    public void FatalErrorHalted_IsActionable(int status, string expected) =>
        StageFailureMessages.FatalErrorHalted(status).Should().Be(expected);

    [Theory]
    [InlineData(401, true)]
    [InlineData(403, true)]
    [InlineData(404, true)]
    [InlineData(400, false)]
    [InlineData(429, false)]
    [InlineData(500, false)]
    [InlineData(null, false)]
    public void IsFatalStatus_OnlyAuthPermissionAndNotFound(int? status, bool expected) =>
        StageFailureMessages.IsFatalStatus(status).Should().Be(expected);

    [Fact]
    public void UndefinedStage_Throws()
    {
        var act = () => StageFailureMessages.NothingToResolve((PipelineStage)99, 0);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("stage");
    }
}
