using System.Globalization;
using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Resilience;

/// <summary>
/// Issue #120 / Epic #96 FR-7, AC-10..AC-13: retries, backoff, <c>Retry-After</c>, per-attempt timeout, throttling,
/// cancellation and safe <see cref="LlmBatchException"/>s, all driven on <see cref="ManualTimeProvider"/>.
/// </summary>
public class LlmResilientExecutorTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    private static string Expected(int retries, string category) =>
        $"{ExecutorHarness.Operation} failed after {retries} retries: {category}.";

    [Fact]
    public async Task FirstAttemptSuccess_ReturnsValue_WithZeroRetries()
    {
        var h = new ExecutorHarness();
        h.Attempt.Succeed("value");

        var result = await h.Finish(h.Run());

        result.Should().Be(("value", 0));
        h.Attempt.Dispatches.Should().Equal(h.Start);
    }

    [Fact]
    public async Task MaxRetriesZero_TransientFailure_MakesExactlyOneAttempt()
    {
        var h = new ExecutorHarness(o => o.Retry.MaxRetries = 0);
        h.Attempt.Fail(ExecutorHarness.Http(503)).Succeed();

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();

        ex.Which.Should().BeEquivalentTo(new { IsTransient = true, RetryCount = 0, HttpStatusCode = (int?)503 });
        ex.Which.Message.Should().Be(Expected(0, "HTTP 503"));
        h.Attempt.Dispatches.Should().HaveCount(1);
        h.Clock.ActiveTimerCount.Should().Be(0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task SuccessAfterKRetries_ReportsK_WithExactBackoffBetweenDispatches(int k)
    {
        var h = new ExecutorHarness();
        h.Attempt.Fail(k, () => ExecutorHarness.Http(503)).Succeed("late");

        var run = h.Run();
        for (var retry = 1; retry <= k; retry++)
        {
            await h.AdvanceWhenPendingAsync(S(Math.Pow(2, retry - 1)));
        }

        (await h.Finish(run)).Should().Be(("late", k));
        h.Attempt.Dispatches.Should().Equal(new[] { 0.0, 1, 3, 7 }.Take(k + 1).Select(s => h.Start + S(s)));
    }

    [Theory]
    [InlineData("429", 429, "HTTP 429")]
    [InlineData("500", 500, "HTTP 500")]
    [InlineData("502", 502, "HTTP 502")]
    [InlineData("503", 503, "HTTP 503")]
    [InlineData("504", 504, "HTTP 504")]
    [InlineData("transport-network", null, "network error")]
    [InlineData("http-request", null, "network error")]
    [InlineData("io", null, "network error")]
    [InlineData("validation", null, "invalid JSON response: invalid JSON")]
    public async Task RetryableFailure_IsRetriedUpToMax_ThenExhaustsAsTransient(string kind, int? status, string category)
    {
        var h = new ExecutorHarness(o => o.Retry.MaxRetries = 2);
        h.Attempt.Fail(3, () => ExecutorHarness.Failure(kind));

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(S(1));
        await h.AdvanceWhenPendingAsync(S(2));

        var ex = await run.Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();
        ex.Which.Should().BeEquivalentTo(new { IsTransient = true, RetryCount = 2, HttpStatusCode = status });
        ex.Which.Message.Should().Be(Expected(2, category));
        ex.Which.InnerException.Should().BeSameAs(h.Attempt.Thrown[^1]);
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(1), h.Start + S(3));
    }

    [Fact]
    public async Task PerAttemptTimeout_IsRetried_ThenExhaustsAsTransientTimeout()
    {
        var h = new ExecutorHarness(o => o.Retry.MaxRetries = 1);
        h.Attempt.Hang().Hang();

        var run = h.Run();
        await h.WaitForAttemptsAsync(1);
        await h.AdvanceWhenPendingAsync(S(60));
        await h.AdvanceWhenPendingAsync(S(1));
        await h.WaitForAttemptsAsync(2);
        await h.AdvanceWhenPendingAsync(S(60));

        var ex = await run.Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();
        ex.Which.Should().BeEquivalentTo(new { IsTransient = true, RetryCount = 1, HttpStatusCode = (int?)null });
        ex.Which.Message.Should().Be(Expected(1, "timeout"));
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(61));
        h.Attempt.Tokens.Should().OnlyContain(t => t.IsCancellationRequested);
    }

    [Fact]
    public async Task PerAttemptTimeout_ThenSuccess_ReportsOneRetry()
    {
        var h = new ExecutorHarness(o => o.RequestTimeoutSeconds = 5);
        h.Attempt.Hang().Succeed("after-timeout");

        var run = h.Run();
        await h.WaitForAttemptsAsync(1);
        await h.AdvanceWhenPendingAsync(S(5));
        await h.AdvanceWhenPendingAsync(S(1));

        (await h.Finish(run)).Should().Be(("after-timeout", 1));
    }

    [Theory]
    [InlineData("503", "502", 502, "HTTP 502")]
    [InlineData("503", "io", null, "network error")]
    [InlineData("validation", "429", 429, "HTTP 429")]
    public async Task Exhaustion_ReportsTheLastFailure(string first, string last, int? status, string category)
    {
        var h = new ExecutorHarness(o => o.Retry.MaxRetries = 1);
        h.Attempt.Fail(ExecutorHarness.Failure(first)).Fail(ExecutorHarness.Failure(last));

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(S(1));

        var ex = await run.Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();
        ex.Which.HttpStatusCode.Should().Be(status);
        ex.Which.Message.Should().Be(Expected(1, category));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task NonRetryableClientError_FailsFastOnFirstAttempt(int status)
    {
        var h = new ExecutorHarness();
        var thrown = ExecutorHarness.Http(status);
        h.Attempt.Fail(thrown).Succeed();

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();

        ex.Which.Should().BeEquivalentTo(new { IsTransient = false, RetryCount = 0, HttpStatusCode = (int?)status });
        ex.Which.Message.Should().Be(Expected(0, $"HTTP {status}"));
        ex.Which.InnerException.Should().BeSameAs(thrown);
        h.Attempt.Dispatches.Should().HaveCount(1);
        h.Clock.ActiveTimerCount.Should().Be(0);
    }

    [Fact]
    public async Task NonRetryableAfterARetry_ReportsRetriesActuallyPerformed()
    {
        var h = new ExecutorHarness();
        h.Attempt.Fail(ExecutorHarness.Http(503)).Fail(ExecutorHarness.Http(400));

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(S(1));

        var ex = await run.Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();
        ex.Which.Should().BeEquivalentTo(new { IsTransient = false, RetryCount = 1, HttpStatusCode = (int?)400 });
        ex.Which.Message.Should().Be(Expected(1, "HTTP 400"));
    }

    [Fact]
    public async Task UnexpectedException_IsWrappedAsNonTransient_WithoutRetry()
    {
        var h = new ExecutorHarness();
        var thrown = new InvalidOperationException("boom");
        h.Attempt.Fail(thrown);

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();

        ex.Which.Should().BeEquivalentTo(new { IsTransient = false, RetryCount = 0, HttpStatusCode = (int?)null });
        ex.Which.Message.Should().Be(Expected(0, "unexpected error"));
        ex.Which.InnerException.Should().BeSameAs(thrown);
        h.Attempt.Dispatches.Should().HaveCount(1);
    }

    [Fact]
    public async Task Backoff_IsCappedAtMaxBackoff()
    {
        var h = new ExecutorHarness(o => { o.Retry.MaxRetries = 4; o.Retry.MaxBackoffMs = 3000; });
        h.Attempt.Fail(4, () => ExecutorHarness.Http(500)).Succeed();

        var run = h.Run();
        foreach (var delay in new[] { 1, 2, 3, 3 })
        {
            await h.AdvanceWhenPendingAsync(S(delay));
        }

        (await h.Finish(run)).RetryCount.Should().Be(4);
        h.Attempt.Dispatches.Should().Equal(new[] { 0, 1, 3, 6, 9 }.Select(s => h.Start + S(s)));
    }

    [Fact]
    public async Task Jitter_UsesInjectedSource_AndStaysWithinBase()
    {
        var h = new ExecutorHarness(o => o.Retry.UseJitter = true, jitter: 0.5);
        h.Attempt.Fail(2, () => ExecutorHarness.Http(503)).Succeed();

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(TimeSpan.FromMilliseconds(500));
        await h.AdvanceWhenPendingAsync(TimeSpan.FromMilliseconds(1000));

        (await h.Finish(run)).RetryCount.Should().Be(2);
        h.Jitter.Calls.Should().BeGreaterThanOrEqualTo(2);
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(0.5), h.Start + S(1.5));
    }

    public static TheoryData<int, string, double> RetryAfterCases => new()
    {
        { 429, "12", 12 },
        { 503, "12", 12 },
        { 429, "0", 0 },
        { 503, ManualTimeProvider.DefaultStart.AddSeconds(30).ToString("r", CultureInfo.InvariantCulture), 30 },
        { 429, ManualTimeProvider.DefaultStart.AddSeconds(30).ToString("r", CultureInfo.InvariantCulture), 30 },
        { 429, "999999", 60 },
        { 503, ManualTimeProvider.DefaultStart.AddDays(2).ToString("r", CultureInfo.InvariantCulture), 60 },
    };

    [Theory]
    [MemberData(nameof(RetryAfterCases))]
    public async Task RetryAfter_OverridesBackoff_ClampedToMax(int status, string retryAfter, double expectedSeconds)
    {
        var h = new ExecutorHarness();
        h.Attempt.Fail(ExecutorHarness.Http(status, retryAfter)).Succeed();

        var run = h.Run();
        if (expectedSeconds > 0)
        {
            await h.AdvanceWhenPendingAsync(S(expectedSeconds));
        }

        (await h.Finish(run)).RetryCount.Should().Be(1);
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(expectedSeconds));
    }

    [Theory]
    [InlineData(429, null)]
    [InlineData(503, null)]
    [InlineData(429, "abc")]
    [InlineData(503, "-5")]
    [InlineData(429, "")]
    public async Task RetryAfter_AbsentOrUnparseable_FallsBackToBackoff(int status, string? retryAfter)
    {
        var h = new ExecutorHarness();
        h.Attempt.Fail(ExecutorHarness.Http(status, retryAfter)).Succeed();

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(S(1));

        (await h.Finish(run)).RetryCount.Should().Be(1);
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(1));
    }

    [Fact]
    public async Task RetryAfter_OnOneRetry_DoesNotResetTheBackoffExponentOfTheNext()
    {
        var h = new ExecutorHarness();
        h.Attempt.Fail(ExecutorHarness.Http(429, "12")).Fail(ExecutorHarness.Http(503)).Succeed();

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(S(12));
        await h.AdvanceWhenPendingAsync(S(2));

        (await h.Finish(run)).RetryCount.Should().Be(2);
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(12), h.Start + S(14));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(250)]
    public async Task CallerCancelledBeforeCall_ThrowsUnwrapped_WithoutAnyAttempt(int minDelayMs)
    {
        var h = new ExecutorHarness(o => o.MinDelayBetweenRequestsMs = minDelayMs);
        h.Attempt.Succeed();

        await h.Run(new CancellationToken(canceled: true)).Invoking(h.Finish).Should().ThrowAsync<OperationCanceledException>();

        h.Attempt.Dispatches.Should().BeEmpty();
    }

    [Fact]
    public async Task CallerCancelledDuringAttempt_ThrowsUnwrapped_WithNoFurtherAttempts()
    {
        var h = new ExecutorHarness();
        using var cts = new CancellationTokenSource();
        h.Attempt.Hang().Succeed();

        var run = h.Run(cts.Token);
        await h.WaitForAttemptsAsync(1);
        await cts.CancelAsync();

        await run.Invoking(h.Finish).Should().ThrowAsync<OperationCanceledException>();
        h.Clock.Advance(TimeSpan.FromHours(1));
        h.Attempt.Dispatches.Should().HaveCount(1);
        h.Clock.ActiveTimerCount.Should().Be(0);
    }

    [Fact]
    public async Task CallerCancelledConcurrentlyWithNonCancellationFailure_IsWrapped_AndNotRetried()
    {
        var h = new ExecutorHarness();
        using var cts = new CancellationTokenSource();
        var raced = ExecutorHarness.Http(503);
        h.Attempt.Fail(ExecutorHarness.Http(503)).Then(async _ =>
        {
            await cts.CancelAsync();
            throw raced;
        }).Succeed();

        var run = h.Run(cts.Token);
        await h.AdvanceWhenPendingAsync(S(1));

        var ex = await run.Invoking(h.Finish).Should().ThrowExactlyAsync<LlmBatchException>();
        ex.Which.Should().BeEquivalentTo(new { IsTransient = true, RetryCount = 1, HttpStatusCode = (int?)503 });
        ex.Which.Message.Should().Be(Expected(1, "HTTP 503"));
        ex.Which.InnerException.Should().BeSameAs(raced);
        h.Clock.Advance(TimeSpan.FromHours(1));
        h.Attempt.Dispatches.Should().HaveCount(2, "a cancelled caller is never retried");
    }

    [Fact]
    public async Task CallerCancelledDuringBackoff_ThrowsUnwrapped_WithNoFurtherAttempts()
    {
        var h = new ExecutorHarness();
        using var cts = new CancellationTokenSource();
        h.Attempt.Fail(ExecutorHarness.Http(503)).Succeed();

        var run = h.Run(cts.Token);
        await h.WaitForTimerDueInAsync(S(1));
        await cts.CancelAsync();

        await run.Invoking(h.Finish).Should().ThrowAsync<OperationCanceledException>();
        h.Clock.Advance(TimeSpan.FromHours(1));
        h.Attempt.Dispatches.Should().HaveCount(1);
    }

    [Fact]
    public async Task CallerCancelledDuringThrottleWait_ThrowsUnwrapped_WithNoFurtherAttempts()
    {
        var h = new ExecutorHarness(o => o.MinDelayBetweenRequestsMs = 5000);
        using var cts = new CancellationTokenSource();
        h.Attempt.Fail(ExecutorHarness.Http(503)).Succeed();

        var run = h.Run(cts.Token);
        await h.AdvanceWhenPendingAsync(S(1));
        await h.WaitForTimerDueInAsync(S(4));
        await cts.CancelAsync();

        await run.Invoking(h.Finish).Should().ThrowAsync<OperationCanceledException>();
        h.Clock.Advance(TimeSpan.FromHours(1));
        h.Attempt.Dispatches.Should().HaveCount(1);
    }

    [Fact]
    public async Task Retries_AreThrottled_ToMinDelayBetweenDispatches()
    {
        var h = new ExecutorHarness(o => o.MinDelayBetweenRequestsMs = 5000);
        h.Attempt.Fail(ExecutorHarness.Http(503)).Succeed();

        var run = h.Run();
        await h.AdvanceWhenPendingAsync(S(1));
        await h.AdvanceWhenPendingAsync(S(4));

        (await h.Finish(run)).RetryCount.Should().Be(1);
        h.Attempt.Dispatches.Should().Equal(h.Start, h.Start + S(5));
    }

    [Fact]
    public async Task ConcurrentCallers_AreThrottled_AndThrottleWaitDoesNotConsumeTheAttemptTimeout()
    {
        var h = new ExecutorHarness(o => { o.MinDelayBetweenRequestsMs = 120_000; o.RequestTimeoutSeconds = 60; });
        var first = h.NewAttempt().Succeed("first");
        var second = h.NewAttempt().Succeed("second");

        (await h.Finish(h.Run(first))).Should().Be(("first", 0));
        var run = h.Run(second);
        await h.WaitForTimerDueInAsync(S(120));
        h.Clock.PendingDueIn.Should().Equal([S(120)], "the per-attempt timeout must not start before the throttle wait ends");
        h.Clock.Advance(S(120));

        (await h.Finish(run)).Should().Be(("second", 0));
        second.Dispatches.Should().Equal(h.Start + S(120));
    }

    public static TheoryData<string> PropagatedExceptions => new() { "missing-key", "argument", "argument-null" };

    [Theory]
    [MemberData(nameof(PropagatedExceptions))]
    public async Task ConfigurationAndInputErrors_PropagateUnwrapped_AfterOneAttempt(string kind)
    {
        var h = new ExecutorHarness();
        Exception thrown = kind switch
        {
            "missing-key" => new MissingGeminiApiKeyException(),
            "argument" => new ArgumentException("bad batch"),
            _ => new ArgumentNullException("batch"),
        };
        h.Attempt.Fail(thrown).Succeed();

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<Exception>();

        ex.Which.Should().BeSameAs(thrown);
        h.Attempt.Dispatches.Should().HaveCount(1);
        h.Clock.ActiveTimerCount.Should().Be(0);
    }

    [Theory]
    [InlineData("503", true, "HTTP 503", false)]
    [InlineData("transport-network", true, "network error", true)]
    [InlineData("http-request", true, "network error", true)]
    [InlineData("io", true, "network error", true)]
    [InlineData("validation", true, "invalid JSON response: invalid JSON", false)]
    [InlineData("400", false, "HTTP 400", false)]
    [InlineData("unexpected", false, "unexpected error", true)]
    public async Task ExceptionMessage_NeverContainsInnerExceptionText(
        string kind, bool transient, string category, bool causeTextInChain)
    {
        var h = new ExecutorHarness(o => o.Retry.MaxRetries = 0);
        h.Attempt.Fail(ExecutorHarness.Failure(kind, ExecutorHarness.Sentinel));

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();

        ex.Which.IsTransient.Should().Be(transient);
        ex.Which.Message.Should().Be(Expected(0, category)).And.NotContain(ExecutorHarness.Sentinel);
        if (causeTextInChain)
        {
            ex.Which.ToString().Should().Contain(ExecutorHarness.Sentinel, "the cause stays reachable only as the inner exception");
        }
        else
        {
            ex.Which.ToString().Should().NotContain(ExecutorHarness.Sentinel, "body-echoing causes are never chained");
        }
    }

    // ------------------------------------------------------------------ Epic #138 FR-2: provider detail

    [Theory]
    [InlineData(403, "PERMISSION_DENIED", "Your API key was reported as leaked. Please use another API key.",
        "HTTP 403 (PERMISSION_DENIED): Your API key was reported as leaked. Please use another API key.")]
    [InlineData(403, "PERMISSION_DENIED", "no period", "HTTP 403 (PERMISSION_DENIED): no period.")]
    [InlineData(404, "NOT_FOUND", null, "HTTP 404 (NOT_FOUND).")]
    [InlineData(401, null, "Bad creds.", "HTTP 401: Bad creds.")]
    [InlineData(400, null, null, "HTTP 400.")]
    public async Task ProviderDetail_IsCarriedIntoMessageAndProperties_WithASinglePeriod(
        int status, string? providerStatus, string? providerMessage, string detail)
    {
        var h = new ExecutorHarness();
        h.Attempt.Fail(new ConCal.Llm.Transport.GeminiTransportException(
            status, null, providerStatus: providerStatus, providerMessage: providerMessage));

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();

        ex.Which.Message.Should().Be($"{ExecutorHarness.Operation} failed after 0 retries: {detail}");
        ex.Which.Message.Should().NotEndWith("..");
        ex.Which.ProviderStatus.Should().Be(providerStatus);
        ex.Which.ProviderMessage.Should().Be(providerMessage);
        ex.Which.HttpStatusCode.Should().Be(status);
    }

    [Fact]
    public async Task NonTransportFailure_HasNoProviderDetail()
    {
        var h = new ExecutorHarness(o => o.Retry.MaxRetries = 0);
        h.Attempt.Fail(new InvalidOperationException(ExecutorHarness.Sentinel));

        var ex = await h.Run().Invoking(h.Finish).Should().ThrowAsync<LlmBatchException>();

        ex.Which.Message.Should().Be(Expected(0, "unexpected error"));
        ex.Which.ProviderStatus.Should().BeNull();
        ex.Which.ProviderMessage.Should().BeNull();
    }
}
