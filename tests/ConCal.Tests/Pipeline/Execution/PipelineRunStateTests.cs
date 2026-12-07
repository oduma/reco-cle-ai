using ConCal.Pipeline.Execution;

namespace ConCal.Tests.Pipeline.Execution;

public sealed class PipelineRunStateTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Ctor_ThresholdBelowOne_Throws(int threshold)
    {
        var act = () => new PipelineRunState(CancellationToken.None, threshold);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxConsecutiveFailures");
    }

    [Fact]
    public void NewState_IsNotHalted()
    {
        using var state = new PipelineRunState(CancellationToken.None, 3);

        state.ConsecutiveFailures.Should().Be(0);
        state.IsCircuitBreakerTripped.Should().BeFalse();
        state.IsShutdownRequested.Should().BeFalse();
        state.IsHalted.Should().BeFalse();
        state.StageToken.IsCancellationRequested.Should().BeFalse();
    }

    [Fact]
    public void ReachingThreshold_TripsBreaker_AndCancelsStageToken()
    {
        using var state = new PipelineRunState(CancellationToken.None, 3);

        state.RecordBatchFailure().Should().BeFalse();
        state.RecordBatchFailure().Should().BeFalse();
        state.IsCircuitBreakerTripped.Should().BeFalse();

        state.RecordBatchFailure().Should().BeTrue();

        state.ConsecutiveFailures.Should().Be(3);
        state.IsCircuitBreakerTripped.Should().BeTrue();
        state.StageToken.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public void FailuresAfterTrip_ReturnFalse_ButKeepCounting()
    {
        using var state = new PipelineRunState(CancellationToken.None, 1);

        state.RecordBatchFailure().Should().BeTrue();
        state.RecordBatchFailure().Should().BeFalse();

        state.ConsecutiveFailures.Should().Be(2);
        state.IsCircuitBreakerTripped.Should().BeTrue();
    }

    [Fact]
    public void Success_ResetsCounter()
    {
        using var state = new PipelineRunState(CancellationToken.None, 3);
        state.RecordBatchFailure();
        state.RecordBatchFailure();

        state.RecordBatchSuccess();

        state.ConsecutiveFailures.Should().Be(0);
    }

    [Fact]
    public void FailFailSuccessFail_NeverTripsAtThresholdThree()
    {
        using var state = new PipelineRunState(CancellationToken.None, 3);

        state.RecordBatchFailure().Should().BeFalse();
        state.RecordBatchFailure().Should().BeFalse();
        state.RecordBatchSuccess();
        state.RecordBatchFailure().Should().BeFalse();

        state.ConsecutiveFailures.Should().Be(1);
        state.IsCircuitBreakerTripped.Should().BeFalse();
        state.StageToken.IsCancellationRequested.Should().BeFalse();
    }

    [Fact]
    public async Task ConcurrentFailures_AtThresholdOne_ExactlyOneCallerSeesTrue()
    {
        using var state = new PipelineRunState(CancellationToken.None, 1);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var callers = Enumerable.Range(0, 16)
            .Select(_ => Task.Run(async () =>
            {
                await gate.Task;
                return state.RecordBatchFailure();
            }))
            .ToArray();
        gate.SetResult();

        var results = await Task.WhenAll(callers);

        results.Count(tripped => tripped).Should().Be(1);
        state.ConsecutiveFailures.Should().Be(16);
        state.IsCircuitBreakerTripped.Should().BeTrue();
    }

    [Fact]
    public void ShutdownToken_CancelsStageToken_WithoutTrippingBreaker()
    {
        using var shutdown = new CancellationTokenSource();
        using var state = new PipelineRunState(shutdown.Token, 3);

        shutdown.Cancel();

        state.StageToken.IsCancellationRequested.Should().BeTrue();
        state.IsShutdownRequested.Should().BeTrue();
        state.IsCircuitBreakerTripped.Should().BeFalse();
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void IsHalted_CoversEveryCombination(bool shutdownRequested, bool breakerTripped, bool expected)
    {
        using var shutdown = new CancellationTokenSource();
        using var state = new PipelineRunState(shutdown.Token, 1);

        if (shutdownRequested)
        {
            shutdown.Cancel();
        }

        if (breakerTripped)
        {
            state.RecordBatchFailure();
        }

        state.IsShutdownRequested.Should().Be(shutdownRequested);
        state.IsCircuitBreakerTripped.Should().Be(breakerTripped);
        state.IsHalted.Should().Be(expected);
    }

    [Fact]
    public void Dispose_IsSafeToCallTwice()
    {
        var state = new PipelineRunState(CancellationToken.None, 3);

        state.Dispose();
        var again = () => state.Dispose();

        again.Should().NotThrow();
    }

    // ------------------------------------------------------------------ Epic #138 FR-3.2: fatal halt

    [Fact]
    public void RecordFatalBatchFailure_HaltsImmediately_WithFatalReason()
    {
        using var state = new PipelineRunState(CancellationToken.None, 5);

        state.RecordFatalBatchFailure().Should().BeTrue();

        state.ConsecutiveFailures.Should().Be(1);
        state.IsFatalErrorHalted.Should().BeTrue();
        state.IsCircuitBreakerTripped.Should().BeFalse();
        state.IsHalted.Should().BeTrue();
        state.StageToken.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public void RecordFatalBatchFailure_SecondCall_ReturnsFalse()
    {
        using var state = new PipelineRunState(CancellationToken.None, 5);

        state.RecordFatalBatchFailure().Should().BeTrue();
        state.RecordFatalBatchFailure().Should().BeFalse();

        state.ConsecutiveFailures.Should().Be(2);
        state.IsFatalErrorHalted.Should().BeTrue();
    }

    [Fact]
    public void FatalAfterBreakerTripped_ReturnsFalse_AndKeepsBreakerReason()
    {
        using var state = new PipelineRunState(CancellationToken.None, 1);

        state.RecordBatchFailure().Should().BeTrue();
        state.RecordFatalBatchFailure().Should().BeFalse();

        state.IsCircuitBreakerTripped.Should().BeTrue();
        state.IsFatalErrorHalted.Should().BeFalse();
    }

    [Fact]
    public void ThresholdAfterFatal_ReturnsFalse_AndKeepsFatalReason()
    {
        using var state = new PipelineRunState(CancellationToken.None, 2);

        state.RecordFatalBatchFailure().Should().BeTrue();
        state.RecordBatchFailure().Should().BeFalse("the threshold is reached but the run already halted");

        state.ConsecutiveFailures.Should().Be(2);
        state.IsFatalErrorHalted.Should().BeTrue();
        state.IsCircuitBreakerTripped.Should().BeFalse();
    }

    [Fact]
    public void ShutdownOnly_IsNotFatal()
    {
        using var shutdown = new CancellationTokenSource();
        using var state = new PipelineRunState(shutdown.Token, 3);

        shutdown.Cancel();

        state.IsFatalErrorHalted.Should().BeFalse();
        state.IsHalted.Should().BeTrue();
    }

    [Fact]
    public async Task ConcurrentFatalAndThresholdFailures_ExactlyOneCallerSeesTrue()
    {
        using var state = new PipelineRunState(CancellationToken.None, 1);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var callers = Enumerable.Range(0, 32)
            .Select(i => Task.Run(async () =>
            {
                await gate.Task;
                return i % 2 == 0 ? state.RecordFatalBatchFailure() : state.RecordBatchFailure();
            }))
            .ToArray();
        gate.SetResult();

        var results = await Task.WhenAll(callers);

        results.Count(won => won).Should().Be(1);
        (state.IsFatalErrorHalted ^ state.IsCircuitBreakerTripped).Should().BeTrue("halt reasons are mutually exclusive");
        state.ConsecutiveFailures.Should().Be(32);
    }
}
