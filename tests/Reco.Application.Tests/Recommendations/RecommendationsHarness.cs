using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Abstractions;
using Reco.Application.Recommendations.Commands;
using Reco.Application.Recommendations.Models;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.Recommendations;

/// <summary>
/// Application-level harness for <see cref="GetRecommendationsCommandHandler"/> (replaces the legacy
/// <c>OrchestrationHarness</c>): every port is substituted, while <see cref="TrackEnricher"/> and
/// <see cref="SessionContextAssembler"/> are real and the clock is fixed.
/// </summary>
internal sealed class RecommendationsHarness
{
    public const string Template = "Recommend between {minTracks} and {maxTracks} tracks.";
    public const string Narrative = "Here is some **jazz** for you.";
    public const int AiReplyId = 42;

    public static readonly DateTimeOffset Earlier = new(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public IPromptSetRepository PromptSets { get; } = Substitute.For<IPromptSetRepository>();
    public IAppSettingsRepository SettingsRepository { get; } = Substitute.For<IAppSettingsRepository>();
    public IAppSettingsReader Settings { get; } = Substitute.For<IAppSettingsReader>();
    public ISessionHistoryRepository Sessions { get; } = Substitute.For<ISessionHistoryRepository>();
    public IRecommendationHistoryRepository History { get; } = Substitute.For<IRecommendationHistoryRepository>();
    public ISuggestionCache Cache { get; } = Substitute.For<ISuggestionCache>();
    public IGeminiGateway Gemini { get; } = Substitute.For<IGeminiGateway>();
    public IOllamaGateway Ollama { get; } = Substitute.For<IOllamaGateway>();
    public IClementineLibraryGateway Library { get; } = Substitute.For<IClementineLibraryGateway>();
    public IAlbumArtGateway AlbumArt { get; } = Substitute.For<IAlbumArtGateway>();
    public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();
    public IDomainEventDispatcher Dispatcher { get; } = Substitute.For<IDomainEventDispatcher>();
    public IDateTimeProvider Clock { get; } = Substitute.For<IDateTimeProvider>();

    /// <summary>Every event batch passed to the dispatcher, copied at dispatch time.</summary>
    public List<List<IDomainEvent>> Dispatched { get; } = [];

    /// <summary>Every session event passed to <see cref="ISessionHistoryRepository.AddEventAsync"/>.</summary>
    public List<SessionEvent> AddedEvents { get; } = [];

    public RecommendationsHarness()
    {
        Clock.UtcNow.Returns(Now);

        // Every setting resolves to its caller-supplied fallback unless a test overrides it.
        Settings.GetStringAsync(Arg.Any<SettingKey>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<string>(1));
        Settings.GetIntAsync(Arg.Any<SettingKey>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<int>(1));
        Settings.GetDoubleAsync(Arg.Any<SettingKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<double>(1));
        Settings.GetBoolAsync(Arg.Any<SettingKey>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.ArgAt<bool>(1));

        GivenPromptSet("Default", useSession: true);
        GivenActiveEvents();
        GivenRecentHistory();
        GivenSession(AiReplyId);
        GivenLibrary();

        Sessions.AddEventAsync(Arg.Do<SessionEvent>(AddedEvents.Add), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<SessionEvent>().EventType == SessionEventType.AiReply ? AiReplyId : 7);

        Dispatcher.DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(e => Dispatched.Add([.. e])), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        AlbumArt.GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), Arg.Any<CancellationToken>())
            .Returns(ci => (IReadOnlyList<string?>)[.. ci.Arg<IReadOnlyList<TrackIdentity>>().Select(t => $"art:{t.Title}")]);

        GivenGemini(Narrative, Track("So What", "Miles Davis", "Kind of Blue"));
        GivenOllama(Narrative, Track("Naima", "John Coltrane"));
    }

    public GetRecommendationsCommandHandler CreateSut() =>
        new(
            PromptSets,
            SettingsRepository,
            Settings,
            new SessionContextAssembler(Sessions, Settings, Clock),
            Sessions,
            History,
            Cache,
            Gemini,
            Ollama,
            new TrackEnricher(Library, AlbumArt, Settings),
            UnitOfWork,
            Dispatcher,
            Clock);

    public Task<GetRecommendationsResult> SendAsync(GetRecommendationsCommand command, CancellationToken ct = default) =>
        CreateSut().Handle(command, ct);

    public Task<GetRecommendationsResult> SendAsync(
        string prompt = "jazz",
        string? provider = null,
        string? mood = null,
        string? promptSetName = null,
        string? location = null,
        string? weather = null,
        string? mode = null,
        IReadOnlyList<TrackIdentity>? activeTracks = null) =>
        SendAsync(new GetRecommendationsCommand(prompt, provider, mood, promptSetName, location, weather, mode, activeTracks));

    /// <summary>Sends a Discuss-mode turn, optionally with the tracks the client reports as displayed.</summary>
    public Task<GetRecommendationsResult> DiscussAsync(
        string prompt = "jazz",
        string? provider = null,
        string? mood = null,
        string? location = null,
        string? weather = null,
        IReadOnlyList<TrackIdentity>? activeTracks = null) =>
        SendAsync(prompt, provider, mood, location: location, weather: weather, mode: "discuss", activeTracks: activeTracks);

    // ── Builders ──────────────────────────────────────────────────────────

    public static TrackIdentity Track(string title, string artist, string? album = null) =>
        TrackIdentity.Create(title, artist, album);

    public static PromptSet Set(string name, bool useSession, string template = Template, int id = 1) =>
        PromptSet.Create(id, PromptSetName.Create(name), useSession, PromptTemplate.Create(template), Earlier);

    // ── Givens ────────────────────────────────────────────────────────────

    public void GivenPromptSet(string name, bool useSession, string template = Template, int id = 1) =>
        PromptSets.GetByNameAsync(PromptSetName.Create(name), Arg.Any<CancellationToken>())
            .Returns(Set(name, useSession, template, id));

    public void GivenNoPromptSet(string name) =>
        PromptSets.GetByNameAsync(PromptSetName.Create(name), Arg.Any<CancellationToken>())
            .Returns((PromptSet?)null);

    public void GivenActiveName(string? value)
    {
        var key = SettingKey.Create(AppSettingKeys.ActivePromptSetName);
        SettingsRepository.GetAsync(key, Arg.Any<CancellationToken>())
            .Returns(value is null ? null : AppSetting.Create(key, value, Earlier));
    }

    public void GivenString(string key, string value) =>
        Settings.GetStringAsync(SettingKey.Create(key), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(value);

    public void GivenInt(string key, int value) =>
        Settings.GetIntAsync(SettingKey.Create(key), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(value);

    public void GivenActiveEvents(params SessionEvent[] events) =>
        Sessions.GetActiveEventsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(events);

    public void GivenRecentHistory(params TrackIdentity[] tracks) =>
        History.GetRecentAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns([.. tracks.Select(t => RecommendationHistoryEntry.Create(1, t, Earlier))]);

    public void GivenSession(params int[] activeBlockIds) =>
        Sessions.GetSessionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => ListeningSession.Restore(ci.ArgAt<string>(0), null, activeBlockIds));

    /// <summary>The session carries a stored active reply id (e.g. after a rewind) plus its active blocks.</summary>
    public void GivenSessionWithActiveReply(int? activeReplyId, params int[] activeBlockIds) =>
        Sessions.GetSessionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => ListeningSession.Restore(ci.ArgAt<string>(0), activeReplyId, activeBlockIds));

    /// <summary>The stored suggestions of <paramref name="aiReplyId"/> (<see langword="null"/> = none stored).</summary>
    public void GivenSuggestions(int aiReplyId, IReadOnlyList<TrackIdentity>? tracks) =>
        Sessions.GetSuggestionsAsync(aiReplyId, Arg.Any<CancellationToken>()).Returns(tracks);

    public void GivenLibrary(params LocalTrackRecord[] records) =>
        Library.LoadInventoryAsync(Arg.Any<CancellationToken>()).Returns(records);

    public static LocalTrackRecord Local(string title, string artist, string path = "/music/x.flac", double duration = 300) =>
        LocalTrackRecord.Create(TrackIdentity.Create(title, artist), path, duration);

    public void GivenGemini(string narrative, params TrackIdentity[] tracks) =>
        Gemini.GetRecommendationAsync(
                Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationMessage>>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new LlmRecommendationResult(narrative, tracks));

    public void GivenOllama(string narrative, params TrackIdentity[] tracks) =>
        Ollama.GetRecommendationAsync(
                Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationMessage>>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new LlmRecommendationResult(narrative, tracks));

    public void GivenOllamaThrows(Exception exception) =>
        Ollama.GetRecommendationAsync(
                Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationMessage>>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns<LlmRecommendationResult>(_ => throw exception);

    public void GivenCached(params string[] titles) =>
        Cache.WasRecentlySuggested(Arg.Is<TrackIdentity>(t => titles.Contains(t.Title))).Returns(true);

    // ── Captures ──────────────────────────────────────────────────────────

    /// <summary>The prompt the LLM (Gemini or Ollama) received in its single call.</summary>
    public string GeminiPrompt() => (string)Gemini.ReceivedCalls().Single().GetArguments()[0]!;

    public string OllamaPrompt() => (string)Ollama.ReceivedCalls().Single().GetArguments()[0]!;

    public object?[] GeminiArgs() => Gemini.ReceivedCalls().Single().GetArguments();

    public object?[] OllamaArgs() => Ollama.ReceivedCalls().Single().GetArguments();

    public static string ExpectedSystemInstruction(int min = 10, int max = 20, string template = Template) =>
        PromptTemplate.Create(template)
            .BuildSystemInstruction(TrackCountRange.Create(min, max), PromptDefaults.ResponseFormatAppendix);

    public static string ExpectedDiscussSystemInstruction(int min = 10, int max = 20, string template = Template) =>
        PromptTemplate.Create(template)
            .BuildSystemInstruction(TrackCountRange.Create(min, max), PromptDefaults.DiscussResponseFormatAppendix);
}
