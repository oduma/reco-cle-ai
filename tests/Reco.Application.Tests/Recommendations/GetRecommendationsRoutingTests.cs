// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #49, Epic #3 FR-1.5):
//   ProviderPreference.From(Provider): gemini (default) -> IGeminiGateway(model: null), UsedFallback false;
//   inner-whisper / inner-shout -> IOllamaGateway with OLLAMA_WHISPER_MODEL ("llama3.1:8b") /
//   OLLAMA_SHOUT_MODEL ("gemma4:e4b"). Ollama LlmProviderException with IsTransientConnectionFailure ->
//   Gemini fallback (ProviderUsed Gemini, UsedFallback true). Non-transient errors and cancellation propagate.
// Ported from legacy ProviderRoutingTests.
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.Recommendations.RecommendationsHarness;

namespace Reco.Application.Tests.Recommendations;

public class GetRecommendationsRoutingTests
{
    private readonly RecommendationsHarness _h = new();

    [Theory]
    [InlineData(null)]
    [InlineData("gemini")]
    [InlineData("something-else")]
    public async Task Gemini_IsCalledWithFullInstructionAndNullModel(string? provider)
    {
        var result = await _h.SendAsync(provider: provider);

        var args = _h.GeminiArgs();
        args[0].Should().Be("jazz");
        args[2].Should().Be(ExpectedSystemInstruction());
        args[3].Should().BeNull();
        _h.Ollama.ReceivedCalls().Should().BeEmpty();
        result.ProviderUsed.Should().Be(ProviderPreference.Gemini);
        result.UsedFallback.Should().BeFalse();
        result.Narrative.Should().Be(Narrative);
        result.Mode.Should().Be(ChatMode.Recommend);
    }

    [Theory]
    [InlineData("inner-whisper", "llama3.1:8b")]
    [InlineData("INNER-SHOUT", "gemma4:e4b")]
    public async Task LocalProviders_CallOllamaWithDefaultModel(string provider, string model)
    {
        var result = await _h.SendAsync(provider: provider);

        var args = _h.OllamaArgs();
        args[0].Should().Be("jazz");
        args[2].Should().Be(ExpectedSystemInstruction());
        args[3].Should().Be(model);
        _h.Gemini.ReceivedCalls().Should().BeEmpty();
        result.ProviderUsed.Should().Be(ProviderPreference.From(provider));
        result.UsedFallback.Should().BeFalse();
        result.Mode.Should().Be(ChatMode.Recommend);
        result.Tracks.Should().ContainSingle().Which.Title.Should().Be("Naima");
    }

    [Theory]
    [InlineData("inner-whisper", AppSettingKeys.OllamaWhisperModel)]
    [InlineData("inner-shout", AppSettingKeys.OllamaShoutModel)]
    public async Task LocalProviders_UseConfiguredModel(string provider, string key)
    {
        _h.GivenString(key, "custom:1b");

        await _h.SendAsync(provider: provider);

        _h.OllamaArgs()[3].Should().Be("custom:1b");
    }

    [Fact]
    public async Task OllamaTransientFailure_FallsBackToGemini()
    {
        _h.GivenOllamaThrows(new LlmProviderException("Ollama", "refused", isTransientConnectionFailure: true));

        var result = await _h.SendAsync(provider: "inner-whisper");

        var args = _h.GeminiArgs();
        args[0].Should().Be("jazz");
        args[2].Should().Be(ExpectedSystemInstruction());
        args[3].Should().BeNull();
        result.ProviderUsed.Should().Be(ProviderPreference.Gemini);
        result.UsedFallback.Should().BeTrue();
        result.Mode.Should().Be(ChatMode.Recommend);
        result.Tracks.Should().ContainSingle().Which.Title.Should().Be("So What");
        _h.Dispatched.Single().OfType<Domain.Recommendations.Events.RecommendationsGeneratedEvent>()
            .Single().ProviderUsed.Should().Be(ProviderPreference.Gemini);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(429)]
    [InlineData(500)]
    public async Task OllamaHttpError_DoesNotFallBack(int status)
    {
        var error = new LlmProviderException("Ollama", "boom", statusCode: status);
        _h.GivenOllamaThrows(error);

        var act = () => _h.SendAsync(provider: "inner-shout");

        (await act.Should().ThrowAsync<LlmProviderException>()).Which.Should().BeSameAs(error);
        _h.Gemini.ReceivedCalls().Should().BeEmpty();
        _h.AddedEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task OllamaCallerCancellation_Propagates()
    {
        _h.GivenOllamaThrows(new OperationCanceledException());

        var act = () => _h.SendAsync(provider: "inner-whisper");

        await act.Should().ThrowAsync<OperationCanceledException>();
        _h.Gemini.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task CancellationToken_IsForwardedToTheLlm()
    {
        using var cts = new CancellationTokenSource();

        await _h.SendAsync(new Reco.Application.Recommendations.Commands.GetRecommendationsCommand("jazz"), cts.Token);

        _h.GeminiArgs()[4].Should().Be(cts.Token);
    }

    [Fact]
    public async Task PromptTimestamp_IsTakenBeforeTheLlmCall()
    {
        var beforeLlm = Now.AddSeconds(-30);
        _h.Clock.UtcNow.Returns(beforeLlm, Now);

        await _h.SendAsync();

        _h.AddedEvents.Single(e => e.EventType == SessionEventType.UserChat).Timestamp.Should().Be(beforeLlm);
        _h.AddedEvents.Single(e => e.EventType == SessionEventType.AiReply).Timestamp.Should().Be(Now);
    }

    [Fact]
    public async Task History_IsForwardedToOllama()
    {
        _h.GivenActiveEvents(SessionEvent.CreateUserChat(1, Earlier, "Default", "hello"));

        await _h.SendAsync(provider: "inner-whisper");

        ((IReadOnlyList<ConversationMessage>)_h.OllamaArgs()[1]!).Should()
            .ContainSingle().Which.Content.Should().Be("hello");
    }
}
