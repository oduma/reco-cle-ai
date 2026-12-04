namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-7 (FR-5): null batches, empty batches and invalid items never reach the transport,
/// the throttle or the clock.
/// </summary>
public class ConCalLlmGatewayValidationTests
{
    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task NullBatch_ThrowsArgumentNullException_WithZeroTransportCalls(string name)
    {
        var harness = new GatewayHarness();

        var act = () => GatewayCase.Get(name).Invoke(harness.Gateway, BatchKind.Null, CancellationToken.None);

        (await act.Should().ThrowExactlyAsync<ArgumentNullException>()).Which.ParamName.Should().Be("batch");
        harness.Transport.CallCount.Should().Be(0);
        harness.Clock.CreatedTimerCount.Should().Be(0);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task EmptyBatch_ReturnsEmptyResultWithZeroRetries_WithoutTransportThrottleOrClock(string name)
    {
        // A throttle with a 250 ms spacing whose slot was just reserved: any dispatch attempt would have to wait.
        var harness = new GatewayHarness(llm => llm.MinDelayBetweenRequestsMs = 250);
        await harness.Throttler.WaitAsync(CancellationToken.None);
        var timersBefore = harness.Clock.CreatedTimerCount;

        var call = GatewayCase.Get(name).Invoke(harness.Gateway, BatchKind.Empty, CancellationToken.None);

        call.IsCompletedSuccessfully.Should().BeTrue("an empty batch must short-circuit synchronously");
        var outcome = await call;
        outcome.Items.Should().BeEmpty();
        outcome.RetryCount.Should().Be(0);
        harness.Transport.CallCount.Should().Be(0);
        harness.Clock.CreatedTimerCount.Should().Be(timersBefore);
        harness.Clock.GetUtcNow().Should().Be(TestSupport.ManualTimeProvider.DefaultStart);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task EmptyBatch_WithCancelledToken_StillReturnsEmptyResult(string name)
    {
        var harness = new GatewayHarness();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var outcome = await GatewayCase.Get(name).Invoke(harness.Gateway, BatchKind.Empty, cts.Token);

        outcome.Items.Should().BeEmpty();
        harness.Transport.CallCount.Should().Be(0);
    }

    [Theory]
    [InlineData(GatewayCase.Credits, nameof(BatchKind.NullElement))]
    [InlineData(GatewayCase.Credits, nameof(BatchKind.NullField))]
    [InlineData(GatewayCase.Credits, nameof(BatchKind.DuplicateId))]
    [InlineData(GatewayCase.Albums, nameof(BatchKind.NullElement))]
    [InlineData(GatewayCase.Albums, nameof(BatchKind.NullField))]
    [InlineData(GatewayCase.Albums, nameof(BatchKind.DuplicateId))]
    [InlineData(GatewayCase.Titles, nameof(BatchKind.NullElement))]
    [InlineData(GatewayCase.Titles, nameof(BatchKind.NullField))]
    [InlineData(GatewayCase.Titles, nameof(BatchKind.DuplicateId))]
    public async Task InvalidItems_ThrowArgumentException_WithZeroTransportCalls(string name, string kind)
    {
        var harness = new GatewayHarness();

        var act = () => GatewayCase.Get(name).Invoke(harness.Gateway, Enum.Parse<BatchKind>(kind), CancellationToken.None);

        var thrown = (await act.Should().ThrowExactlyAsync<ArgumentException>()).Which;
        thrown.ParamName.Should().Be("batch");
        harness.Transport.CallCount.Should().Be(0);
        harness.Clock.CreatedTimerCount.Should().Be(0);
    }
}
