// -----------------------------------------------------------------------------
// Smoke tests (Sub-Issue #32, Epic #6): every bounded-context port can be
// substituted with NSubstitute and returns a configured stub value, so the
// Phase 3 handlers can be unit-tested against these ports.
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Application.Recommendations.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.MusicalDiary;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.Ports;

public class PortSubstitutionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly TrackIdentity Track = TrackIdentity.Create("Teardrop", "Massive Attack", "Mezzanine");
    private static readonly SettingKey GeminiModelKey = SettingKey.Create(AppSettingKeys.GeminiModel);

    // ---- SettingsAndPrompts ------------------------------------------------

    [Fact]
    public async Task IAppSettingsReader_CanBeSubstituted()
    {
        var reader = Substitute.For<IAppSettingsReader>();
        reader.GetIntAsync(GeminiModelKey, 10, Arg.Any<CancellationToken>()).Returns(42);

        (await reader.GetIntAsync(GeminiModelKey, 10)).Should().Be(42);
    }

    [Fact]
    public async Task IAppSettingsRepository_CanBeSubstituted()
    {
        var setting = AppSetting.Create(GeminiModelKey, "gemini-2.5-pro", Now);
        var repository = Substitute.For<IAppSettingsRepository>();
        repository.GetAsync(GeminiModelKey, Arg.Any<CancellationToken>()).Returns(setting);

        (await repository.GetAsync(GeminiModelKey)).Should().BeSameAs(setting);
    }

    [Fact]
    public async Task IPromptSetRepository_CanBeSubstituted()
    {
        var promptSet = PromptSet.Create(
            7, PromptSetName.Default, useSession: true, PromptTemplate.Create("Recommend {minTracks}-{maxTracks}"), Now);
        var repository = Substitute.For<IPromptSetRepository>();
        repository.GetByNameAsync(PromptSetName.Default, Arg.Any<CancellationToken>()).Returns(promptSet);

        (await repository.GetByNameAsync(PromptSetName.Default)).Should().BeSameAs(promptSet);
    }

    // ---- MusicalDiary --------------------------------------------------------

    [Fact]
    public async Task IDiaryRepository_CanBeSubstituted()
    {
        var today = new DateOnly(2026, 12, 1);
        var date = DiaryDate.From(today.AddDays(-1));
        var entry = DiaryEntry.Create(date, "Dear diary...", today, Now, wasForcedRegeneration: false);
        var repository = Substitute.For<IDiaryRepository>();
        repository.GetAsync(date, Arg.Any<CancellationToken>()).Returns(entry);

        (await repository.GetAsync(date)).Should().BeSameAs(entry);
    }

    // ---- SessionHistory ------------------------------------------------------

    [Fact]
    public async Task ISessionHistoryRepository_CanBeSubstituted()
    {
        var snapshot = new SessionHistorySnapshot(
            [SessionHistoryTurn.Create(1, SessionEventType.UserChat, "hi", Now, false, Mood.Normal)], ActiveReplyId: null);
        var repository = Substitute.For<ISessionHistoryRepository>();
        repository.GetSnapshotAsync("Default", Arg.Any<CancellationToken>()).Returns(snapshot);

        (await repository.GetSnapshotAsync("Default")).Should().BeSameAs(snapshot);
    }

    // ---- Recommendations -----------------------------------------------------

    [Fact]
    public async Task IRecommendationHistoryRepository_CanBeSubstituted()
    {
        IReadOnlyList<RecommendationHistoryEntry> recent = [RecommendationHistoryEntry.Create(1, Track, Now)];
        var repository = Substitute.For<IRecommendationHistoryRepository>();
        repository.GetRecentAsync(100, Arg.Any<CancellationToken>()).Returns(recent);

        (await repository.GetRecentAsync(100)).Should().BeSameAs(recent);
    }

    [Fact]
    public void ISuggestionCache_CanBeSubstituted()
    {
        var cache = Substitute.For<ISuggestionCache>();
        cache.WasRecentlySuggested(Track).Returns(true);

        cache.WasRecentlySuggested(Track).Should().BeTrue();
    }

    // ---- LibraryIntegration --------------------------------------------------

    [Fact]
    public async Task ILlmGateway_CanBeSubstituted()
    {
        var result = new LlmRecommendationResult("Try these.", [Track]);
        var gateway = Substitute.For<ILlmGateway>();
        gateway.GetRecommendationAsync("trip-hop", Arg.Any<IReadOnlyList<ConversationMessage>>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(result);

        (await gateway.GetRecommendationAsync("trip-hop", [])).Should().BeSameAs(result);
    }

    [Fact]
    public async Task IGeminiGateway_CanBeSubstituted()
    {
        var gateway = Substitute.For<IGeminiGateway>();
        gateway.GenerateDiaryEntryAsync("diary", "gemini-2.5-pro", Arg.Any<CancellationToken>()).Returns("Entry");

        (await gateway.GenerateDiaryEntryAsync("diary", "gemini-2.5-pro")).Should().Be("Entry");
    }

    [Fact]
    public async Task IOllamaGateway_CanBeSubstituted()
    {
        var result = new LlmRecommendationResult(string.Empty, []);
        var gateway = Substitute.For<IOllamaGateway>();
        gateway.GetRecommendationAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<ConversationMessage>>(),
            Arg.Any<string?>(), "llama3.1:8b", Arg.Any<CancellationToken>()).Returns(result);

        (await gateway.GetRecommendationAsync("x", [], model: "llama3.1:8b")).Should().BeSameAs(result);
    }

    [Fact]
    public async Task ILastFmGateway_CanBeSubstituted()
    {
        var gateway = Substitute.For<ILastFmGateway>();
        gateway.GetAlbumArtUrlAsync(Track, Arg.Any<CancellationToken>()).Returns("https://img/art.png");

        (await gateway.GetAlbumArtUrlAsync(Track)).Should().Be("https://img/art.png");
    }

    [Fact]
    public async Task IAlbumArtGateway_CanBeSubstituted()
    {
        IReadOnlyList<TrackIdentity> tracks = [Track, TrackIdentity.Create("Angel", "Massive Attack")];
        IReadOnlyList<string?> urls = ["https://img/teardrop.png", null];
        var gateway = Substitute.For<IAlbumArtGateway>();
        gateway.GetAlbumArtUrlsAsync(tracks, Arg.Any<CancellationToken>()).Returns(urls);

        (await gateway.GetAlbumArtUrlsAsync(tracks)).Should().Equal("https://img/teardrop.png", null);
    }

    [Fact]
    public async Task IClementineLibraryGateway_CanBeSubstituted()
    {
        IReadOnlyList<LocalTrackRecord> inventory = [LocalTrackRecord.Create(Track, "/music/teardrop.mp3", 330)];
        var gateway = Substitute.For<IClementineLibraryGateway>();
        gateway.LoadInventoryAsync(Arg.Any<CancellationToken>()).Returns(inventory);

        (await gateway.LoadInventoryAsync()).Should().BeSameAs(inventory);
    }

    [Fact]
    public async Task IClementineLauncherGateway_CanBeSubstituted()
    {
        var failure = ClementineLaunchResult.Failure("Clementine is not installed.");
        var gateway = Substitute.For<IClementineLauncherGateway>();
        gateway.AddToPlaylistAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(failure);

        (await gateway.AddToPlaylistAsync(["/music/teardrop.mp3"])).Should().BeSameAs(failure);
    }

    [Fact]
    public async Task IEnvironmentalContextGateway_CanBeSubstituted()
    {
        var location = GeoLocation.Create("Bristol", "United Kingdom", 51.45, -2.58);
        var weather = WeatherSnapshot.Create(12.5, 20, 3);
        var gateway = Substitute.For<IEnvironmentalContextGateway>();
        gateway.GetLocationAsync(Arg.Any<CancellationToken>()).Returns(location);
        gateway.GetCurrentWeatherAsync(location, Arg.Any<CancellationToken>()).Returns(weather);

        (await gateway.GetLocationAsync()).Should().BeSameAs(location);
        (await gateway.GetCurrentWeatherAsync(location)).Should().BeSameAs(weather);
    }
}
