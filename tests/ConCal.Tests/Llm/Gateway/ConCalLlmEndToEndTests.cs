using System.Net;
using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-2 end-to-end: the DI-composed gateway over the real <c>GoogleGenAiContentTransport</c>
/// and a <see cref="RecordingHttpMessageHandler"/>. The key comes only from the guard, lazily, and only as a header.
/// </summary>
public class ConCalLlmEndToEndTests
{
    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task EmptyBatch_NeverCallsGuard_NorHandler(string name)
    {
        var handler = RecordingHttpMessageHandler.Success();
        using var composition = new GatewayComposition(handler);

        var outcome = await GatewayCase.Get(name).Invoke(composition.Gateway, BatchKind.Empty, CancellationToken.None);

        outcome.Items.Should().BeEmpty();
        outcome.RetryCount.Should().Be(0);
        composition.Guard.DidNotReceive().GetRequiredApiKey();
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public void ResolvingTheGateway_NeverCallsGuard()
    {
        var handler = RecordingHttpMessageHandler.Success();
        using var composition = new GatewayComposition(handler);

        composition.Gateway.Should().NotBeNull();
        composition.Guard.DidNotReceive().GetRequiredApiKey();
        handler.CallCount.Should().Be(0);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task MissingKey_PropagatesUnwrapped_WithZeroRetries_AndNoRequest(string name)
    {
        var missing = new MissingGeminiApiKeyException();
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(_ => throw missing);
        var handler = RecordingHttpMessageHandler.Success();
        using var composition = new GatewayComposition(
            handler, guard, new Dictionary<string, string?> { ["Llm:Retry:MaxRetries"] = "3" });

        var act = () => composition.Finish(composition.Start(GatewayCase.Get(name), BatchKind.Valid));

        (await act.Should().ThrowExactlyAsync<MissingGeminiApiKeyException>()).Which.Should().BeSameAs(missing);
        guard.Received(1).GetRequiredApiKey();
        handler.CallCount.Should().Be(0);
        composition.Clock.GetUtcNow().Should().Be(ManualTimeProvider.DefaultStart);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task Success_SendsKeyOnlyInHeader_PayloadAndModel_AndMapsResult(string name)
    {
        var @case = GatewayCase.Get(name);
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(GatewayComposition.GeminiText(@case.ValidResponse)));
        using var composition = new GatewayComposition(
            handler, overrides: new Dictionary<string, string?> { ["Llm:Model"] = "gemini-e2e-model-k4" });

        var outcome = await composition.Finish(composition.Start(@case, BatchKind.Valid));

        outcome.RetryCount.Should().Be(0);
        outcome.Items.Should().BeEquivalentTo(@case.ExpectedItems, o => o.RespectingRuntimeTypes());
        var request = handler.Requests.Should().ContainSingle().Subject;
        request.Headers.GetValues("x-goog-api-key").Should().Equal(GatewayComposition.SentinelKey);
        request.RequestUri!.Query.Should().NotContain("key=");
        request.RequestUri.ToString().Should().NotContain(GatewayComposition.SentinelKey);
        request.RequestUri.AbsolutePath.Should().Contain("gemini-e2e-model-k4");
        var body = handler.RequestBodies.Should().ContainSingle().Subject;
        body.Should().NotContain(GatewayComposition.SentinelKey);
        body.Should().Contain("\"responseMimeType\":\"application/json\"");
        body.Should().NotContain("\"temperature\"").And.NotContain("\"topP\"").And.NotContain("\"topK\"");
        composition.Guard.Received(1).GetRequiredApiKey();
    }

    [Fact]
    public async Task TwoBatches_AskTheGuardOnlyOnce()
    {
        var @case = GatewayCase.Get(GatewayCase.Albums);
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(GatewayComposition.GeminiText(@case.ValidResponse)));
        using var composition = new GatewayComposition(handler);

        await composition.Finish(composition.Start(@case, BatchKind.Valid));
        await composition.Finish(composition.Start(@case, BatchKind.Valid));

        handler.CallCount.Should().Be(2);
        composition.Guard.Received(1).GetRequiredApiKey();
    }

    [Fact]
    public async Task Http429ThenSuccess_ThroughRealTransport_RetriesOnce()
    {
        var @case = GatewayCase.Get(GatewayCase.Credits);
        var responses = new Queue<HttpResponseMessage>(
        [
            RecordingHttpMessageHandler.GeminiError((HttpStatusCode)429, "RESOURCE_EXHAUSTED", "slow down"),
            GatewayComposition.GeminiText(@case.ValidResponse),
        ]);
        var handler = new RecordingHttpMessageHandler((_, _) => Task.FromResult(responses.Dequeue()));
        using var composition = new GatewayComposition(handler);

        var run = composition.Start(@case, BatchKind.Valid);
        await composition.Clock.AdvanceWhenPendingAsync(GatewayComposition.FirstBackoff, run);
        var outcome = await composition.Finish(run);

        outcome.RetryCount.Should().Be(1);
        handler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task Http401_ThroughRealTransport_FailsFast()
    {
        var handler = RecordingHttpMessageHandler.Error(HttpStatusCode.Unauthorized, "UNAUTHENTICATED");
        using var composition = new GatewayComposition(handler);

        var act = () => composition.Finish(composition.Start(GatewayCase.Get(GatewayCase.Titles), BatchKind.Valid));

        var ex = (await act.Should().ThrowExactlyAsync<LlmBatchException>()).Which;
        ex.IsTransient.Should().BeFalse();
        ex.RetryCount.Should().Be(0);
        ex.HttpStatusCode.Should().Be(401);
        handler.CallCount.Should().Be(1);
    }
}
