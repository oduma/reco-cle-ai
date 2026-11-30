using Microsoft.Extensions.Logging.Abstractions;
using Reco.Api.DTOs;
using Reco.Api.Models;
using Reco.Api.Services;

namespace Reco.Api.Tests.Services;

/// <summary>
/// Shared substitute wiring for <see cref="RecommendationOrchestrationService"/> tests
/// (AlbumArtEnrichmentTests, MoodAnnotationTests, ProviderRoutingTests).
/// Mirrors the Phase 21/22 constructor and call signatures in one place so the suites
/// cannot drift independently again.
/// </summary>
internal sealed class OrchestrationHarness
{
    public const string ActivePromptSetName = "Harness Set";
    public const string PromptTemplate      = "harness-template {minTracks}-{maxTracks}";
    public const string SystemInstruction   = "harness-built-system-instruction";
    public const int    MinTracks           = 10;
    public const int    MaxTracks           = 20;

    public IGeminiGatewayService   Gemini            { get; } = Substitute.For<IGeminiGatewayService>();
    public IOllamaGatewayService   Ollama            { get; } = Substitute.For<IOllamaGatewayService>();
    public IClementineService      Clementine        { get; } = Substitute.For<IClementineService>();
    public ISuggestionCacheService Cache             { get; } = Substitute.For<ISuggestionCacheService>();
    public ILastFmGatewayService   LastFm            { get; }
    public ISessionContextBuilder  SessionCtxBuilder { get; } = Substitute.For<ISessionContextBuilder>();
    public ISessionHistoryService  SessionHistory    { get; } = Substitute.For<ISessionHistoryService>();
    public IAppSettingsService     Settings          { get; } = Substitute.For<IAppSettingsService>();
    public IAiPromptService        AiPrompts         { get; } = Substitute.For<IAiPromptService>();
    public IPromptSetService       PromptSets        { get; } = Substitute.For<IPromptSetService>();

    /// <summary>Last enriched prompt sent to either gateway.</summary>
    public string CapturedPrompt { get; private set; } = string.Empty;

    public OrchestrationHarness(
        ILastFmGatewayService? lastFm = null,
        IReadOnlyList<TrackSuggestion>? tracks = null,
        int aiReplyId = 1,
        string whisperModel = "llama3.1:8b",
        string shoutModel = "gemma4:e4b",
        bool useRealMoodAnnotations = false)
    {
        LastFm = lastFm ?? Substitute.For<ILastFmGatewayService>();
        var result = new MusicRecommendationResult("narrative", tracks ?? []);

        // ── Prompt set resolution (Phase 21) ─────────────────────────────────
        PromptSets.GetActivePromptSetNameAsync().Returns(ActivePromptSetName);
        PromptSets.GetByNameAsync(Arg.Any<string>())
                  .Returns(ci => Task.FromResult<PromptSet?>(
                      new PromptSet(1, ci.ArgAt<string>(0), UseSession: true, PromptTemplate)));

        // ── System instruction (Phase 22) ────────────────────────────────────
        AiPrompts.BuildSystemInstruction(PromptTemplate, MinTracks, MaxTracks).Returns(SystemInstruction);
        if (useRealMoodAnnotations)
        {
            AiPrompts.GetMoodAnnotationAsync(Arg.Any<string?>())
                     .Returns(ci =>
                     {
                         var m = ci.ArgAt<string?>(0);
                         return string.IsNullOrWhiteSpace(m)
                             ? Task.FromResult<string?>(null)
                             : Task.FromResult(AiPromptDefaults.GetMoodAnnotation(m));
                     });
        }
        else
        {
            AiPrompts.GetMoodAnnotationAsync(Arg.Any<string?>()).Returns(Task.FromResult<string?>(null));
        }

        // ── Gateways ─────────────────────────────────────────────────────────
        Gemini.GetMusicRecommendationAsync(
                  Arg.Do<string>(p => CapturedPrompt = p),
                  Arg.Any<IReadOnlyList<ConversationTurn>>(),
                  Arg.Any<string?>(),
                  Arg.Any<CancellationToken>())
              .Returns(Task.FromResult(result));

        Ollama.GetMusicRecommendationAsync(
                  Arg.Do<string>(p => CapturedPrompt = p),
                  Arg.Any<IReadOnlyList<ConversationTurn>>(),
                  Arg.Any<string>(),
                  Arg.Any<string?>(),
                  Arg.Any<CancellationToken>())
              .Returns(Task.FromResult(result));

        // ── Local library / cache ────────────────────────────────────────────
        Clementine.LoadInventoryAsync(Arg.Any<CancellationToken>())
                  .Returns(Task.FromResult<IReadOnlyList<LocalTrack>>([]));
        Cache.ExcludeRecentlySuggested(Arg.Any<IReadOnlyList<TrackSuggestion>>())
             .Returns(ci => ci.ArgAt<IReadOnlyList<TrackSuggestion>>(0));

        // ── Session ──────────────────────────────────────────────────────────
        SessionCtxBuilder.BuildAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                         .Returns(Task.FromResult(new SessionContext([], null, new MemoryStatus(0, 25))));
        SessionHistory.LogAiReplyAsync(Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<string>())
                      .Returns(Task.FromResult(aiReplyId));
        SessionHistory.GetRecentRecommendationHistoryAsync(Arg.Any<int>())
                      .Returns(Task.FromResult<IReadOnlyList<RawTrack>>([]));

        // ── Settings: fallback pass-through, with model overrides ────────────
        Settings.GetStringAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(ci => Task.FromResult(ci.ArgAt<string>(1)));
        Settings.GetStringAsync("OLLAMA_WHISPER_MODEL", Arg.Any<string>()).Returns(Task.FromResult(whisperModel));
        Settings.GetStringAsync("OLLAMA_SHOUT_MODEL",   Arg.Any<string>()).Returns(Task.FromResult(shoutModel));
        Settings.GetIntAsync(Arg.Any<string>(), Arg.Any<int>())
                .Returns(ci => Task.FromResult(ci.ArgAt<int>(1)));
        Settings.GetDoubleAsync(Arg.Any<string>(), Arg.Any<double>())
                .Returns(ci => Task.FromResult(ci.ArgAt<double>(1)));
        Settings.GetDoubleAsync("CLEMENTINE_MATCH_THRESHOLD", Arg.Any<double>()).Returns(Task.FromResult(0.75));
    }

    public RecommendationOrchestrationService CreateSut() =>
        new(Gemini, Ollama, Clementine, Cache, LastFm,
            SessionCtxBuilder, SessionHistory,
            Settings, AiPrompts, PromptSets,
            NullLogger<RecommendationOrchestrationService>.Instance);
}
