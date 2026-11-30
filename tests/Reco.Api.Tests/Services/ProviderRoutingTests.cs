using Reco.Api.DTOs;

namespace Reco.Api.Tests.Services;

public class ProviderRoutingTests
{
    private static OrchestrationHarness Harness(
        string whisperModel = "llama3.1:8b", string shoutModel = "gemma4:e4b")
        => new(whisperModel: whisperModel, shoutModel: shoutModel);

    [Fact]
    public async Task Inner_whisper_calls_ollama_with_whisper_model()
    {
        var h = Harness("llama3.1:8b", "gemma4:e4b");

        await h.CreateSut().GetRecommendationsAsync("jazz", "inner-whisper");

        await h.Ollama.Received(1).GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            "llama3.1:8b", Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Inner_shout_calls_ollama_with_shout_model()
    {
        var h = Harness("llama3.1:8b", "gemma4:e4b");

        await h.CreateSut().GetRecommendationsAsync("jazz", "inner-shout");

        await h.Ollama.Received(1).GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            "gemma4:e4b", Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Gemini_provider_does_not_call_ollama()
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("jazz", "gemini");

        await h.Gemini.Received(1).GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>());
        await h.Ollama.DidNotReceive().GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        await h.Ollama.DidNotReceive().GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Inner_whisper_providerUsed_is_returned_in_response()
    {
        var response = await Harness().CreateSut().GetRecommendationsAsync("jazz", "inner-whisper");

        response.ProviderUsed.Should().Be("inner-whisper");
    }

    [Fact]
    public async Task Inner_shout_providerUsed_is_returned_in_response()
    {
        var response = await Harness().CreateSut().GetRecommendationsAsync("jazz", "inner-shout");

        response.ProviderUsed.Should().Be("inner-shout");
    }

    // ── Phase 9 ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task AiReplyEventId_is_present_in_gemini_response()
    {
        var response = await Harness().CreateSut().GetRecommendationsAsync("jazz", "gemini");

        response.AiReplyEventId.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task AiReplyEventId_is_present_in_inner_whisper_response()
    {
        var response = await Harness().CreateSut().GetRecommendationsAsync("jazz", "inner-whisper");

        response.AiReplyEventId.Should().BeGreaterThanOrEqualTo(0);
    }

    // ── Phase 22: system instruction forwarding ──────────────────────────────

    [Fact]
    public async Task Gemini_receives_system_instruction_built_from_active_prompt_set()
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("jazz", "gemini");

        h.AiPrompts.Received(1).BuildSystemInstruction(
            OrchestrationHarness.PromptTemplate, OrchestrationHarness.MinTracks, OrchestrationHarness.MaxTracks);
        await h.Gemini.Received(1).GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            OrchestrationHarness.SystemInstruction, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("inner-whisper", "llama3.1:8b")]
    [InlineData("inner-shout",   "gemma4:e4b")]
    public async Task Ollama_receives_system_instruction_built_from_active_prompt_set(string provider, string model)
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("jazz", provider);

        await h.Ollama.Received(1).GetMusicRecommendationAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationTurn>>(),
            model, OrchestrationHarness.SystemInstruction, Arg.Any<CancellationToken>());
    }
}
