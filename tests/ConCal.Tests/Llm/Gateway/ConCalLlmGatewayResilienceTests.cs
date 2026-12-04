using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm.Parsing;
using ConCal.Llm.Transport;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-9 and AC-12 end-to-end through the gateway: parsing runs inside the retried attempt,
/// id mismatches are retried and exhausted, 4xx fails fast, and caller cancellation / missing key propagate.
/// </summary>
public class ConCalLlmGatewayResilienceTests
{
    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task MissingIdThenValid_SucceedsWithRetryCountOne(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Respond(@case.MissingIdResponse).Respond(@case.ValidResponse);

        var run = harness.Start(@case);
        await harness.AdvanceBackoffAsync(1);
        var outcome = await harness.Finish(run);

        outcome.RetryCount.Should().Be(1);
        outcome.Items.Should().BeEquivalentTo(@case.ExpectedItems, o => o.RespectingRuntimeTypes());
        harness.Transport.CallCount.Should().Be(2);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task AlwaysUnknownId_ExhaustsRetries_AsTransientWithoutStatus(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Always(@case.UnknownIdResponse("x"));

        var run = harness.Start(@case);
        await harness.AdvanceAllBackoffsAsync(harness.Options.Llm.Retry.MaxRetries);
        var act = () => harness.Finish(run);

        var ex = (await act.Should().ThrowExactlyAsync<LlmBatchException>()).Which;
        ex.IsTransient.Should().BeTrue();
        ex.RetryCount.Should().Be(harness.Options.Llm.Retry.MaxRetries);
        ex.HttpStatusCode.Should().BeNull();
        ex.InnerException.Should().BeOfType<LlmResponseValidationException>();
        ex.Message.Should().Contain(name);
        harness.Transport.CallCount.Should().Be(harness.Options.Llm.Retry.MaxRetries + 1);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task Http401_FailsFast_WithZeroRetries(string name)
    {
        var harness = new GatewayHarness();
        harness.Transport.Throw(new GeminiTransportException(401, null, new HttpRequestException("unauthorized")));

        var act = () => harness.Finish(harness.Start(GatewayCase.Get(name)));

        var ex = (await act.Should().ThrowExactlyAsync<LlmBatchException>()).Which;
        ex.IsTransient.Should().BeFalse();
        ex.RetryCount.Should().Be(0);
        ex.HttpStatusCode.Should().Be(401);
        harness.Transport.CallCount.Should().Be(1);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task PreCancelledCallerToken_PropagatesOperationCanceled_WithZeroTransportCalls(string name)
    {
        var harness = new GatewayHarness();
        harness.Transport.Always(GatewayCase.Get(name).ValidResponse);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => harness.Finish(harness.Start(GatewayCase.Get(name), BatchKind.Valid, cts.Token));

        var thrown = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
        thrown.Should().NotBeOfType<LlmBatchException>();
        harness.Transport.CallCount.Should().Be(0);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task CallerCancellationDuringTransportCall_PropagatesOperationCanceled_WithoutRetry(string name)
    {
        var harness = new GatewayHarness();
        harness.Transport.Hang();
        using var cts = new CancellationTokenSource();

        var run = harness.Start(GatewayCase.Get(name), BatchKind.Valid, cts.Token);
        await harness.Clock.WaitUntilAsync(() => harness.Transport.CallCount == 1, "one transport call", run);
        await cts.CancelAsync();
        var act = () => harness.Finish(run);

        (await act.Should().ThrowAsync<OperationCanceledException>()).Which.Should().NotBeOfType<LlmBatchException>();
        harness.Transport.CallCount.Should().Be(1);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task CallerToken_IsLinkedIntoTheTransportToken(string name)
    {
        var harness = new GatewayHarness();
        harness.Transport.Respond(GatewayCase.Get(name).ValidResponse);
        using var cts = new CancellationTokenSource();

        await harness.Finish(harness.Start(GatewayCase.Get(name), BatchKind.Valid, cts.Token));

        harness.Transport.Calls.Should().ContainSingle().Which.Token.CanBeCanceled.Should().BeTrue();
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task MissingApiKey_PropagatesSameInstanceUnwrapped_WithoutRetry(string name)
    {
        var missing = new MissingGeminiApiKeyException();
        var harness = new GatewayHarness();
        harness.Transport.Throw(missing);

        var act = () => harness.Finish(harness.Start(GatewayCase.Get(name)));

        (await act.Should().ThrowExactlyAsync<MissingGeminiApiKeyException>()).Which.Should().BeSameAs(missing);
        harness.Transport.CallCount.Should().Be(1);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task PerAttemptTimeoutThenSuccess_RetriesWithRetryCountOne(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Hang().Respond(@case.ValidResponse);

        var run = harness.Start(@case);
        await harness.Clock.AdvanceWhenPendingAsync(harness.AttemptTimeout, run);
        await harness.AdvanceBackoffAsync(1);
        var outcome = await harness.Finish(run);

        outcome.RetryCount.Should().Be(1);
        harness.Transport.CallCount.Should().Be(2);
    }
}
