using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.Recommendations.Abstractions;
using Reco.Application.Recommendations.Models;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.Recommendations.Events;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Recommendations.Commands;

/// <summary>
/// Handles <see cref="GetRecommendationsCommand"/> (Epic #3 FR-1): resolves the prompt set, builds the
/// system instruction and enriched prompt, routes to Gemini or Ollama (with transient Ollama → Gemini
/// fallback), logs the exchange, and annotates the tracks through the suggestion cache and
/// <see cref="TrackEnricher"/>.
/// </summary>
public sealed class GetRecommendationsCommandHandler(
    IPromptSetRepository promptSets,
    IAppSettingsRepository settingsRepository,
    IAppSettingsReader settings,
    SessionContextAssembler sessionContextAssembler,
    ISessionHistoryRepository sessions,
    IRecommendationHistoryRepository recommendationHistory,
    ISuggestionCache suggestionCache,
    IGeminiGateway gemini,
    IOllamaGateway ollama,
    TrackEnricher enricher,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<GetRecommendationsCommand, GetRecommendationsResult>
{
    /// <summary>The message returned when no track survived the provider answer and the avoid filter.</summary>
    public const string NoTracksMessage = "No specific tracks were identified for this request.";

    private const int DefaultMinTracks = 10;
    private const int DefaultMaxTracks = 20;
    private const int NoRepeatHistorySize = 100;
    private const int DefaultMemorySize = 25;
    private const int DefaultHistoryMaxRows = 10_000;
    private const int DefaultCacheMinutes = 60;
    private const string DefaultWhisperModel = "llama3.1:8b";
    private const string DefaultShoutModel = "gemma4:e4b";

    private static readonly SettingKey MinTracksKey = SettingKey.Create(AppSettingKeys.RecommendationMinTracks);
    private static readonly SettingKey MaxTracksKey = SettingKey.Create(AppSettingKeys.RecommendationMaxTracks);
    private static readonly SettingKey AvoidedArtistsKey = SettingKey.Create(AppSettingKeys.AvoidedArtists);
    private static readonly SettingKey WhisperModelKey = SettingKey.Create(AppSettingKeys.OllamaWhisperModel);
    private static readonly SettingKey ShoutModelKey = SettingKey.Create(AppSettingKeys.OllamaShoutModel);
    private static readonly SettingKey MemorySizeKey = SettingKey.Create(AppSettingKeys.SessionMemorySize);
    private static readonly SettingKey HistoryMaxRowsKey = SettingKey.Create(AppSettingKeys.RecommendationHistoryMaxRows);
    private static readonly SettingKey CacheMinutesKey = SettingKey.Create(AppSettingKeys.RecommendationSuggestionCacheMinutes);

    public async Task<GetRecommendationsResult> Handle(GetRecommendationsCommand request, CancellationToken cancellationToken)
    {
        var mode = ChatMode.From(request.Mode);

        var promptSet = await ResolvePromptSetAsync(request.PromptSetName, cancellationToken);
        var promptSetName = promptSet.Name.Value;
        var systemInstruction = promptSet.Template.BuildSystemInstruction(
            await GetTrackCountRangeAsync(cancellationToken),
            mode.IsDiscuss ? PromptDefaults.DiscussResponseFormatAppendix : PromptDefaults.ResponseFormatAppendix);

        var context = promptSet.UseSession
            ? await sessionContextAssembler.AssembleAsync(promptSetName, cancellationToken)
            : new SessionContext([], null);

        // Discuss mode neither filters tracks nor tells the AI what to avoid, so the list is never read.
        IReadOnlyList<AvoidedArtist> avoidedArtists = mode.IsDiscuss
            ? []
            : AvoidedArtistsFilter.Parse(await settings.GetStringAsync(AvoidedArtistsKey, string.Empty, cancellationToken));
        var mood = ParseMood(request.Mood);
        var enrichedPrompt = await ComposeEnrichedPromptAsync(
            request, mode, promptSet, context.Preamble, avoidedArtists, mood, cancellationToken);

        var promptTimestamp = clock.UtcNow;
        var (result, providerUsed, usedFallback) = await AskProviderAsync(
            ProviderPreference.From(request.Provider), enrichedPrompt, context.History, systemInstruction, cancellationToken);

        // Defensive guard: a Discuss turn never yields tracks, whatever the provider returned.
        var tracks = mode.IsDiscuss ? [] : AvoidedArtistsFilter.Filter(result.Tracks, t => t.Artist, avoidedArtists);

        await sessions.AddEventAsync(
            SessionEvent.CreateUserChat(0, promptTimestamp, promptSetName, request.Prompt, mood, chatMode: mode),
            cancellationToken);

        var aiReplyId = string.IsNullOrWhiteSpace(result.Narrative)
            ? 0
            : await PersistReplyAsync(promptSetName, result.Narrative, tracks, providerUsed, mode, cancellationToken);

        var (enrichedTracks, message) = mode.IsDiscuss
            ? ([], null)
            : await AnnotateTracksAsync(tracks, cancellationToken);

        return new GetRecommendationsResult(result.Narrative, enrichedTracks, message, providerUsed, usedFallback, aiReplyId, mode);
    }

    // ── Prompt set and system instruction ─────────────────────────────────

    /// <summary>Explicit name → <c>ACTIVE_PROMPT_SET_NAME</c> → "Default" → in-memory default.</summary>
    private async Task<PromptSet> ResolvePromptSetAsync(string? explicitName, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(explicitName)
            && await promptSets.GetByNameAsync(PromptSetName.Create(explicitName), cancellationToken) is { } requested)
        {
            return requested;
        }

        var activeName = PromptSetName.Create(await ActivePromptSetPointer.GetNameAsync(settingsRepository, cancellationToken));
        var promptSet = await promptSets.GetByNameAsync(activeName, cancellationToken);
        if (promptSet is null && !activeName.Equals(PromptSetName.Default))
        {
            promptSet = await promptSets.GetByNameAsync(PromptSetName.Default, cancellationToken);
        }

        return promptSet ?? PromptSet.Create(
            0, PromptSetName.Default, useSession: true,
            PromptTemplate.Create(PromptDefaults.RecommendationInstruction), DateTimeOffset.UnixEpoch);
    }

    /// <summary>Reads the min/max track settings; an invalid pair falls back to 10/20.</summary>
    private async Task<TrackCountRange> GetTrackCountRangeAsync(CancellationToken cancellationToken)
    {
        var min = await settings.GetIntAsync(MinTracksKey, DefaultMinTracks, cancellationToken);
        var max = await settings.GetIntAsync(MaxTracksKey, DefaultMaxTracks, cancellationToken);
        return min < 1 || max < min
            ? TrackCountRange.Create(DefaultMinTracks, DefaultMaxTracks)
            : TrackCountRange.Create(min, max);
    }

    // ── Enriched prompt ───────────────────────────────────────────────────

    /// <summary>The mood to log: <see langword="null"/> when the input is blank or unknown.</summary>
    private static Mood? ParseMood(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null
        : Mood.TryFrom(value, out var mood) ? mood
        : null;

    /// <summary>
    /// Recommend: preamble + environment + no-repeat + avoid + mood + prompt (unchanged).
    /// Discuss: preamble + environment + displayed tracks + mood + prompt.
    /// </summary>
    private async Task<string> ComposeEnrichedPromptAsync(
        GetRecommendationsCommand request,
        ChatMode mode,
        PromptSet promptSet,
        string? preamble,
        IReadOnlyList<AvoidedArtist> avoidedArtists,
        Mood? mood,
        CancellationToken cancellationToken)
    {
        var activeRecommendationsBlock = string.Empty;
        var noRepeatBlock = string.Empty;
        if (mode.IsDiscuss)
        {
            var activeTracks = await ResolveDiscussActiveTracksAsync(promptSet, request.ActiveTracks, cancellationToken);
            activeRecommendationsBlock = RecommendationPromptBuilder.ActiveRecommendationsBlock(activeTracks);
        }
        else
        {
            var recent = await recommendationHistory.GetRecentAsync(NoRepeatHistorySize, cancellationToken);
            noRepeatBlock = RecommendationPromptBuilder.NoRepeatBlock(recent);
        }

        var annotation = await GetMoodAnnotationAsync(mood, cancellationToken);

        return RecommendationPromptBuilder.Compose(
            preamble,
            RecommendationPromptBuilder.EnvironmentLine(request.LocationContext, request.WeatherContext),
            activeRecommendationsBlock,
            noRepeatBlock,
            RecommendationPromptBuilder.AvoidArtistsBlock(avoidedArtists),
            RecommendationPromptBuilder.MoodLine(annotation),
            request.Prompt);
    }

    /// <summary>
    /// The tracks a Discuss turn talks about: the stored suggestions of the session's active reply (which
    /// follows rewinds), else the client-reported tracks, else none. A prompt set without a session never
    /// reads session state.
    /// </summary>
    private async Task<IReadOnlyList<TrackIdentity>> ResolveDiscussActiveTracksAsync(
        PromptSet promptSet, IReadOnlyList<TrackIdentity>? requestedTracks, CancellationToken cancellationToken)
    {
        if (promptSet.UseSession)
        {
            var session = await sessions.GetSessionAsync(promptSet.Name.Value, cancellationToken);
            if (session.ActiveReplyId is { } activeReplyId
                && await sessions.GetSuggestionsAsync(activeReplyId, cancellationToken) is { Count: > 0 } stored)
            {
                return stored;
            }
        }

        return requestedTracks ?? [];
    }

    private async Task<string?> GetMoodAnnotationAsync(Mood? mood, CancellationToken cancellationToken)
    {
        if (mood is null || mood.IsNormal)
        {
            return null;
        }

        var key = SettingKey.Create(mood.AnnotationSettingKey);
        return await settings.GetStringAsync(key, PromptDefaults.All[key.Value], cancellationToken);
    }

    // ── Provider routing ──────────────────────────────────────────────────

    private async Task<(LlmRecommendationResult Result, ProviderPreference ProviderUsed, bool UsedFallback)> AskProviderAsync(
        ProviderPreference provider,
        string prompt,
        IReadOnlyList<ConversationMessage> history,
        string systemInstruction,
        CancellationToken cancellationToken)
    {
        if (!provider.IsLocal)
        {
            return (await AskGeminiAsync(prompt, history, systemInstruction, cancellationToken), ProviderPreference.Gemini, false);
        }

        var model = provider.Equals(ProviderPreference.InnerShout)
            ? await settings.GetStringAsync(ShoutModelKey, DefaultShoutModel, cancellationToken)
            : await settings.GetStringAsync(WhisperModelKey, DefaultWhisperModel, cancellationToken);

        LlmRecommendationResult result;
        var providerUsed = provider;
        var usedFallback = false;
        try
        {
            result = await ollama.GetRecommendationAsync(prompt, history, systemInstruction, model, cancellationToken);
        }
        catch (LlmProviderException ex) when (ex.IsTransientConnectionFailure)
        {
            // Ollama is unreachable (connection refused or timeout not caused by the caller): use the cloud voice.
            result = await AskGeminiAsync(prompt, history, systemInstruction, cancellationToken);
            providerUsed = ProviderPreference.Gemini;
            usedFallback = true;
        }

        return (result, providerUsed, usedFallback);
    }

    private Task<LlmRecommendationResult> AskGeminiAsync(
        string prompt, IReadOnlyList<ConversationMessage> history, string systemInstruction, CancellationToken cancellationToken) =>
        gemini.GetRecommendationAsync(prompt, history, systemInstruction, model: null, cancellationToken);

    // ── Session log, FIFO eviction and permanent history ──────────────────

    /// <summary>
    /// Stores the ai-reply in the sliding window shared by both modes. A Discuss reply then just commits:
    /// it stores no suggestions or permanent history, keeps the active reply and raises no events. A
    /// Recommend reply also stores everything keyed by it, commits, then dispatches events. Returns the reply id.
    /// </summary>
    private async Task<int> PersistReplyAsync(
        string promptSetName,
        string narrative,
        IReadOnlyList<TrackIdentity> tracks,
        ProviderPreference providerUsed,
        ChatMode mode,
        CancellationToken cancellationToken)
    {
        var repliedAt = clock.UtcNow;
        var aiReplyId = await sessions.AddEventAsync(
            SessionEvent.CreateAiReply(0, repliedAt, promptSetName, narrative, chatMode: mode), cancellationToken);
        await sessions.AssignOpenEventsToBlockAsync(aiReplyId, promptSetName, cancellationToken);

        var session = await sessions.GetSessionAsync(promptSetName, cancellationToken);
        var memorySize = await settings.GetIntAsync(MemorySizeKey, DefaultMemorySize, cancellationToken);
        var toEvict = session.ComputeBlocksToEvict(Math.Max(0, memorySize));
        if (toEvict.Count > 0)
        {
            await sessions.DeactivateBlocksAsync(promptSetName, toEvict, cancellationToken);
        }

        if (mode.IsDiscuss)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return aiReplyId;
        }

        if (tracks.Count > 0)
        {
            await sessions.AddSuggestionsAsync(aiReplyId, promptSetName, tracks, cancellationToken);
            var maxRows = await settings.GetIntAsync(HistoryMaxRowsKey, DefaultHistoryMaxRows, cancellationToken);
            await recommendationHistory.AppendAsync(
                [.. tracks.Select(t => RecommendationHistoryEntry.Create(0, t, repliedAt))], cancellationToken);
            await recommendationHistory.TrimAsync(maxRows, cancellationToken);
        }

        session.SetActiveReply(aiReplyId, repliedAt);
        await sessions.SaveActiveReplyAsync(session, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        List<IDomainEvent> events =
        [
            new RecommendationsGeneratedEvent(promptSetName, providerUsed, tracks.Count, aiReplyId, repliedAt),
            .. session.DomainEvents,
        ];
        await dispatcher.DispatchAsync(events, cancellationToken);
        session.ClearDomainEvents();

        return aiReplyId;
    }

    // ── Library annotation, suggestion cache and album art ────────────────

    private async Task<(IReadOnlyList<EnrichedTrack> Tracks, string? Message)> AnnotateTracksAsync(
        IReadOnlyList<TrackIdentity> tracks, CancellationToken cancellationToken)
    {
        if (tracks.Count == 0)
        {
            return ([], NoTracksMessage);
        }

        var matched = await enricher.MatchAsync(tracks, cancellationToken);
        var cacheMinutes = await settings.GetIntAsync(CacheMinutesKey, DefaultCacheMinutes, cancellationToken);
        var toReturn = ApplySuggestionCache(matched.Tracks, TimeSpan.FromMinutes(Math.Max(0, cacheMinutes)));
        var withArt = await enricher.AddAlbumArtAsync(toReturn, cancellationToken);

        return (withArt, matched.LibraryUnavailable ? TrackEnrichmentResult.LibraryUnavailableMessage : null);
    }

    /// <summary>
    /// Drops recently suggested local tracks (unless every local track was recently suggested), keeps every
    /// discovery track, preserves the original order and marks the returned local tracks as suggested.
    /// </summary>
    private List<EnrichedTrack> ApplySuggestionCache(IReadOnlyList<EnrichedTrack> tracks, TimeSpan timeToLive)
    {
        List<EnrichedTrack> local = [.. tracks.Where(t => t.InLocalLibrary)];
        List<EnrichedTrack> fresh = [.. local.Where(t => !suggestionCache.WasRecentlySuggested(t.ToTrackIdentity()))];
        var localToReturn = fresh.Count == 0 && local.Count > 0 ? local : fresh;

        suggestionCache.MarkAsSuggested([.. localToReturn.Select(t => t.ToTrackIdentity())], timeToLive);

        return [.. tracks.Where(t => !t.InLocalLibrary || localToReturn.Contains(t))];
    }
}
