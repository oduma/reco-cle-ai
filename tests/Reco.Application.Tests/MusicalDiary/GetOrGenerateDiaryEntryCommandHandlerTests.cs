// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #40, Epic #2 FR-3.2):
//   sealed record GetOrGenerateDiaryEntryCommand(string Date, bool Force = false, string? Provider = null)
//       : ICommand<DiaryEntryResult>
//   sealed record DiaryEntryResult(string Content, bool IsFromCache, DateTimeOffset GeneratedAt)
//   sealed class DiaryNoActivityException : Exception  ("No conversation data found for {date}.")
//   sealed class GetOrGenerateDiaryEntryCommandHandler(IDiaryRepository, IGeminiGateway, IOllamaGateway,
//       IAppSettingsReader, IUnitOfWork, IDomainEventDispatcher, IDateTimeProvider)
//     - strict date parse + past-date check -> DomainException.
//     - !Force and cached -> cached result; no activity lookup, gateway, save or dispatch.
//     - no activity -> DiaryNoActivityException.
//     - prompt byte-identical to legacy DiaryService.BuildDiaryPrompt.
//     - provider routing: inner-whisper / inner-shout -> Ollama with configured model; else Gemini, model null.
//     - DiaryEntry.Create -> SaveAsync -> SaveChangesAsync -> DispatchAsync (once) -> fresh result.
// -----------------------------------------------------------------------------
using System.Globalization;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.MusicalDiary;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Application.MusicalDiary.Exceptions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;
using Reco.Domain.MusicalDiary.Events;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.MusicalDiary;

public class GetOrGenerateDiaryEntryCommandHandlerTests
{
    private const string PastDate = "2026-11-30";
    private static readonly DateOnly Today = new(2026, 12, 1);
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 15, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CachedAt = new(2026, 11, 30, 23, 0, 0, TimeSpan.Zero);
    private static readonly DiaryDate Past = DiaryDate.Parse(PastDate);

    private readonly IDiaryRepository _repository = Substitute.For<IDiaryRepository>();
    private readonly IGeminiGateway _gemini = Substitute.For<IGeminiGateway>();
    private readonly IOllamaGateway _ollama = Substitute.For<IOllamaGateway>();
    private readonly IAppSettingsReader _settings = Substitute.For<IAppSettingsReader>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly List<DiaryEntry> _saved = [];

    public GetOrGenerateDiaryEntryCommandHandlerTests()
    {
        _clock.UtcToday.Returns(Today);
        _clock.UtcNow.Returns(Now);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        _repository
            .SaveAsync(Arg.Do<DiaryEntry>(_saved.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        _gemini.GenerateDiaryEntryAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("  Gemini diary  ");
        _ollama.GenerateDiaryEntryAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns("Ollama diary");
    }

    private GetOrGenerateDiaryEntryCommandHandler CreateHandler() =>
        new(_repository, _gemini, _ollama, _settings, _unitOfWork, _dispatcher, _clock);

    private static DiaryPromptRecord Prompt(string text, Mood mood, DateTimeOffset timestamp) =>
        DiaryPromptRecord.Create(text, mood, timestamp);

    private void GivenActivity(params DiaryPromptRecord[] prompts) =>
        _repository.GetDayActivityAsync(Past, Arg.Any<CancellationToken>())
            .Returns(DiaryDayActivity.Create(Past, prompts));

    private void GivenDefaultActivity() =>
        GivenActivity(Prompt("Jazz please", Mood.Normal, new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero)));

    private void GivenCached() =>
        _repository.GetAsync(Past, Arg.Any<CancellationToken>()).Returns(DiaryEntry.Restore(Past, "Cached diary", CachedAt));

    private static string LocalTime(DateTimeOffset timestamp) =>
        timestamp.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);

    private string CapturedGeminiPrompt() =>
        (string)_gemini.ReceivedCalls()
            .Single(call => call.GetMethodInfo().Name == nameof(ILlmGateway.GenerateDiaryEntryAsync))
            .GetArguments()[0]!;

    // ── Date validation ──────────────────────────────────────────────────

    [Theory]
    [InlineData("not-a-date")]
    [InlineData("2025/04/01")]
    [InlineData("")]
    [InlineData("2026-12-01")] // today
    [InlineData("2026-12-02")] // future
    public async Task Handle_WithInvalidOrNonPastDate_ThrowsDomainExceptionWithoutSideEffects(string date)
    {
        var act = () => CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(date), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _repository.ReceivedCalls().Should().BeEmpty();
        _gemini.ReceivedCalls().Should().BeEmpty();
        _ollama.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
    }

    // ── Cache ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_CacheHit_ReturnsCachedEntryWithoutGeneration()
    {
        GivenCached();

        var result = await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        result.Should().Be(new DiaryEntryResult("Cached diary", true, CachedAt));
        await _repository.DidNotReceiveWithAnyArgs().GetDayActivityAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
        await _gemini.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
        await _ollama.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_CacheMiss_GeneratesSavesAndReturnsFreshEntry()
    {
        GivenDefaultActivity();

        var result = await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        result.Should().Be(new DiaryEntryResult("Gemini diary", false, Now));
        _saved.Should().ContainSingle().Which.Should().Match<DiaryEntry>(e =>
            e.Date == Past && e.Content == "Gemini diary" && e.CreatedAt == Now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Force_BypassesCacheAndMarksForcedRegeneration()
    {
        GivenCached();
        GivenDefaultActivity();

        var result = await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate, Force: true), CancellationToken.None);

        result.Should().Be(new DiaryEntryResult("Gemini diary", false, Now));
        await _repository.DidNotReceiveWithAnyArgs().GetAsync(default!, default);
        _dispatched.Should().ContainSingle()
            .Which.Should().Be(new DiaryEntryGeneratedEvent(Past, WasForcedRegeneration: true, Now));
    }

    [Fact]
    public async Task Handle_NotForced_DispatchesEventOnceWithoutForcedFlagAndClearsEvents()
    {
        GivenDefaultActivity();

        await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        await _dispatcher.Received(1).DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), Arg.Any<CancellationToken>());
        _dispatched.Should().ContainSingle()
            .Which.Should().Be(new DiaryEntryGeneratedEvent(Past, WasForcedRegeneration: false, Now));
        _saved.Single().DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_SavesAndCommitsBeforeDispatching()
    {
        GivenDefaultActivity();
        using var cts = new CancellationTokenSource();

        await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), cts.Token);

        Received.InOrder(() =>
        {
            _repository.GetAsync(Past, cts.Token);
            _repository.GetDayActivityAsync(Past, cts.Token);
            _gemini.GenerateDiaryEntryAsync(Arg.Any<string>(), null, cts.Token);
            _repository.SaveAsync(Arg.Any<DiaryEntry>(), cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
    }

    // ── No activity ──────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_WithNoActivity_ThrowsDiaryNoActivityException()
    {
        _repository.GetDayActivityAsync(Past, Arg.Any<CancellationToken>()).Returns((DiaryDayActivity?)null);

        var act = () => CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        await act.Should().ThrowExactlyAsync<DiaryNoActivityException>()
            .WithMessage("No conversation data found for 2026-11-30.");
        _gemini.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public void DiaryNoActivityException_FormatsMessageFromDate() =>
        new DiaryNoActivityException(Past).Message.Should().Be("No conversation data found for 2026-11-30.");

    // ── Provider routing ─────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("gemini")]
    [InlineData("unknown-provider")]
    public async Task Handle_DefaultProvider_UsesGeminiWithNullModel(string? provider)
    {
        GivenDefaultActivity();

        await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate, Provider: provider), CancellationToken.None);

        await _gemini.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>());
        _ollama.ReceivedCalls().Should().BeEmpty();
        _settings.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData("inner-whisper", AppSettingKeys.OllamaWhisperModel, "llama3.1:8b")]
    [InlineData("INNER-SHOUT", AppSettingKeys.OllamaShoutModel, "gemma4:e4b")]
    public async Task Handle_InnerVoiceProvider_UsesOllamaWithConfiguredModel(
        string provider, string settingKey, string expectedFallback)
    {
        GivenDefaultActivity();
        _settings.GetStringAsync(SettingKey.Create(settingKey), expectedFallback, Arg.Any<CancellationToken>())
            .Returns("configured-model");

        var result = await CreateHandler().Handle(
            new GetOrGenerateDiaryEntryCommand(PastDate, Provider: provider), CancellationToken.None);

        result.Content.Should().Be("Ollama diary");
        SettingDefaults.All[settingKey].Should().Be(expectedFallback);
        await _ollama.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), "configured-model", Arg.Any<CancellationToken>());
        _gemini.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_GatewayFailure_PropagatesWithoutSaving()
    {
        GivenDefaultActivity();
        _gemini.GenerateDiaryEntryAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns<string>(_ => throw new HttpRequestException("boom"));

        var act = () => CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        await act.Should().ThrowExactlyAsync<HttpRequestException>().WithMessage("boom");
        _saved.Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
    }

    // ── Prompt formatting (characterization of legacy DiaryService.BuildDiaryPrompt) ──

    [Fact]
    public async Task Prompt_IncludesMoodAnnotationForNonNormalMood_ExactLegacyFormat()
    {
        // Ported from DiaryServiceTests.Prompt_includes_mood_annotation_for_non_normal_mood.
        var ts = new DateTimeOffset(2026, 11, 30, 14, 30, 0, TimeSpan.Zero);
        GivenActivity(Prompt("Dark jazz vibes", Mood.Noir, ts));

        await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        var nl = Environment.NewLine;
        CapturedGeminiPrompt().Should().Be(
            $"Date: 2026-11-30{nl}{nl}User's music exploration prompts throughout this day:{nl}{nl}" +
            $"- {LocalTime(ts)} [noir]: Dark jazz vibes");
    }

    [Fact]
    public async Task Prompt_NormalMoodHasNoBracketAnnotation_ExactLegacyFormat()
    {
        // Ported from DiaryServiceTests.Normal_mood_has_no_bracket_annotation.
        var ts = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
        GivenActivity(Prompt("Morning folk", Mood.Normal, ts));

        await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        var nl = Environment.NewLine;
        var prompt = CapturedGeminiPrompt();
        prompt.Should().Be(
            $"Date: 2026-11-30{nl}{nl}User's music exploration prompts throughout this day:{nl}{nl}" +
            $"- {LocalTime(ts)}: Morning folk");
        prompt.Should().NotContain("[normal]");
    }

    [Fact]
    public async Task Prompt_ListsEveryPromptInOrderWithoutTrailingNewline()
    {
        var first = new DateTimeOffset(2026, 11, 30, 8, 5, 0, TimeSpan.Zero);
        var second = new DateTimeOffset(2026, 11, 30, 21, 45, 0, TimeSpan.Zero);
        GivenActivity(Prompt("Morning folk", Mood.Normal, first), Prompt("Night trip", Mood.Psychedelic, second));

        await CreateHandler().Handle(new GetOrGenerateDiaryEntryCommand(PastDate), CancellationToken.None);

        var nl = Environment.NewLine;
        CapturedGeminiPrompt().Should().Be(
            $"Date: 2026-11-30{nl}{nl}User's music exploration prompts throughout this day:{nl}{nl}" +
            $"- {LocalTime(first)}: Morning folk{nl}" +
            $"- {LocalTime(second)} [psychedelic]: Night trip");
    }
}
