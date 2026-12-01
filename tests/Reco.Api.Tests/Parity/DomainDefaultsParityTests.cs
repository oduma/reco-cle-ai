using Reco.Api.Services;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Api.Tests.Parity;

// Drift guard between the legacy Reco.Api defaults and the canonical Reco.Domain constants.
// Contract assumed (Reco.Domain.SettingsAndPrompts):
//   public static class SettingDefaults  { public static IReadOnlyDictionary<string, string> All { get; } }
//   public static class PromptDefaults   { public const string ResponseFormatAppendix; RecommendationInstruction;
//                                          DiarySystemInstruction; SessionMemoryInstruction; MoodAnnotation*;
//                                          public static IReadOnlyDictionary<string, string> All { get; } }
//   public static class AppSettingKeys   { public const string <Name> = "<LEGACY_KEY>"; ... }
//   public sealed class PromptTemplate   { public static PromptTemplate Create(string? text);
//                                          public string BuildSystemInstruction(TrackCountRange, string appendix); }
// Legacy sources (read-only): AppSettingDefaults, AiPromptDefaults, AiPromptService.
public class DomainDefaultsParityTests
{
    // ── SettingDefaults vs AppSettingDefaults ──────────────────────────────────

    [Fact]
    public void SettingDefaults_HasSameKeySetAsLegacy()
    {
        SettingDefaults.All.Keys.Should().BeEquivalentTo(AppSettingDefaults.All.Keys);
    }

    public static TheoryData<string> LegacySettingKeys()
    {
        var data = new TheoryData<string>();
        foreach (var key in AppSettingDefaults.All.Keys)
        {
            data.Add(key);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LegacySettingKeys))]
    public void SettingDefaults_ValueMatchesLegacy(string key)
    {
        SettingDefaults.All.Should().ContainKey(key);
        SettingDefaults.All[key].Should().Be(AppSettingDefaults.All[key]);
    }

    [Fact]
    public void SettingDefaults_ClementineExePathMatchesLegacyOnThisOs()
    {
        SettingDefaults.ClementineExePath.Should().Be(AppSettingDefaults.ClementineExePath);
    }

    // ── PromptDefaults vs AiPromptDefaults ─────────────────────────────────────

    [Fact]
    public void ResponseFormatAppendix_MatchesLegacy()
    {
        PromptDefaults.ResponseFormatAppendix.Should().Be(AiPromptDefaults.ResponseFormatAppendix);
    }

    [Fact]
    public void PromptDefaults_HasSameKeySetAsLegacy()
    {
        PromptDefaults.All.Keys.Should().BeEquivalentTo(AiPromptDefaults.All.Keys);
    }

    public static TheoryData<string> LegacyPromptKeys()
    {
        var data = new TheoryData<string>();
        foreach (var key in AiPromptDefaults.All.Keys)
        {
            data.Add(key);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LegacyPromptKeys))]
    public void PromptDefaults_ValueMatchesLegacy(string key)
    {
        PromptDefaults.All.Should().ContainKey(key);
        PromptDefaults.All[key].Should().Be(AiPromptDefaults.All[key]);
    }

    [Fact]
    public void PromptDefaults_NamedConstantsMatchLegacy()
    {
        PromptDefaults.RecommendationInstruction.Should().Be(AiPromptDefaults.RecommendationInstruction);
        PromptDefaults.DiarySystemInstruction.Should().Be(AiPromptDefaults.DiarySystemInstruction);
        PromptDefaults.SessionMemoryInstruction.Should().Be(AiPromptDefaults.SessionMemoryInstruction);
        PromptDefaults.MoodAnnotationPoetic.Should().Be(AiPromptDefaults.MoodAnnotationPoetic);
        PromptDefaults.MoodAnnotationHumorous.Should().Be(AiPromptDefaults.MoodAnnotationHumorous);
        PromptDefaults.MoodAnnotationCosmic.Should().Be(AiPromptDefaults.MoodAnnotationCosmic);
        PromptDefaults.MoodAnnotationMinimalist.Should().Be(AiPromptDefaults.MoodAnnotationMinimalist);
        PromptDefaults.MoodAnnotationRomantic.Should().Be(AiPromptDefaults.MoodAnnotationRomantic);
        PromptDefaults.MoodAnnotationChaotic.Should().Be(AiPromptDefaults.MoodAnnotationChaotic);
        PromptDefaults.MoodAnnotationNoir.Should().Be(AiPromptDefaults.MoodAnnotationNoir);
        PromptDefaults.MoodAnnotationPsychedelic.Should().Be(AiPromptDefaults.MoodAnnotationPsychedelic);
    }

    // ── AppSettingKeys vs legacy key constants ─────────────────────────────────

    [Fact]
    public void AppSettingKeys_MatchLegacyKeyConstants()
    {
        AppSettingKeys.GeminiModel.Should().Be(AppSettingDefaults.GeminiModelKey);
        AppSettingKeys.GeminiBaseUrl.Should().Be(AppSettingDefaults.GeminiBaseUrlKey);
        AppSettingKeys.OllamaBaseUrl.Should().Be(AppSettingDefaults.OllamaBaseUrlKey);
        AppSettingKeys.OllamaWhisperModel.Should().Be(AppSettingDefaults.OllamaWhisperModelKey);
        AppSettingKeys.OllamaShoutModel.Should().Be(AppSettingDefaults.OllamaShoutModelKey);
        AppSettingKeys.LastFmBaseUrl.Should().Be(AppSettingDefaults.LastFmBaseUrlKey);
        AppSettingKeys.ClementineExePath.Should().Be(AppSettingDefaults.ClementineExePathKey);
        AppSettingKeys.ClementineMatchThreshold.Should().Be(AppSettingDefaults.ClementineMatchThresholdKey);
        AppSettingKeys.RecommendationMinTracks.Should().Be(AppSettingDefaults.RecommendationMinTracksKey);
        AppSettingKeys.RecommendationMaxTracks.Should().Be(AppSettingDefaults.RecommendationMaxTracksKey);
        AppSettingKeys.RecommendationSuggestionCacheMinutes.Should()
            .Be(AppSettingDefaults.RecommendationSuggestionCacheMinutesKey);
        AppSettingKeys.RecommendationHistoryMaxRows.Should().Be(AppSettingDefaults.RecommendationHistoryMaxRowsKey);
        AppSettingKeys.SessionMemorySize.Should().Be(AppSettingDefaults.SessionMemorySizeKey);
        AppSettingKeys.SessionDefaultTrackDurationSeconds.Should()
            .Be(AppSettingDefaults.SessionDefaultTrackDurationSecondsKey);

        AppSettingKeys.RecommendationInstruction.Should().Be(AiPromptDefaults.RecommendationInstructionKey);
        AppSettingKeys.DiarySystemInstruction.Should().Be(AiPromptDefaults.DiarySystemInstructionKey);
        AppSettingKeys.SessionMemoryInstruction.Should().Be(AiPromptDefaults.SessionMemoryInstructionKey);
        AppSettingKeys.MoodAnnotationPoetic.Should().Be(AiPromptDefaults.MoodAnnotationPoeticKey);
        AppSettingKeys.MoodAnnotationHumorous.Should().Be(AiPromptDefaults.MoodAnnotationHumorousKey);
        AppSettingKeys.MoodAnnotationCosmic.Should().Be(AiPromptDefaults.MoodAnnotationCosmicKey);
        AppSettingKeys.MoodAnnotationMinimalist.Should().Be(AiPromptDefaults.MoodAnnotationMinimalistKey);
        AppSettingKeys.MoodAnnotationRomantic.Should().Be(AiPromptDefaults.MoodAnnotationRomanticKey);
        AppSettingKeys.MoodAnnotationChaotic.Should().Be(AiPromptDefaults.MoodAnnotationChaoticKey);
        AppSettingKeys.MoodAnnotationNoir.Should().Be(AiPromptDefaults.MoodAnnotationNoirKey);
        AppSettingKeys.MoodAnnotationPsychedelic.Should().Be(AiPromptDefaults.MoodAnnotationPsychedelicKey);
    }

    // ── PromptTemplate.BuildSystemInstruction vs AiPromptService ───────────────

    private static AiPromptService LegacyService() => new(Substitute.For<IAppSettingsService>());

    [Fact]
    public void BuildSystemInstruction_DefaultTemplate_MatchesLegacyService()
    {
        var expected = LegacyService().BuildSystemInstruction(AiPromptDefaults.RecommendationInstruction, 10, 20);

        var actual = PromptTemplate.Create(PromptDefaults.RecommendationInstruction)
            .BuildSystemInstruction(TrackCountRange.Create(10, 20), PromptDefaults.ResponseFormatAppendix);

        actual.Should().Be(expected);
    }

    [Theory]
    [InlineData("", 10, 20)]
    [InlineData("Suggest {minTracks}-{maxTracks}; again {minTracks}.", 3, 7)]
    [InlineData("No tokens here.", 1, 1)]
    public void BuildSystemInstruction_ArbitraryTemplates_MatchLegacyService(string template, int min, int max)
    {
        var expected = LegacyService().BuildSystemInstruction(template, min, max);

        var actual = PromptTemplate.Create(template)
            .BuildSystemInstruction(TrackCountRange.Create(min, max), PromptDefaults.ResponseFormatAppendix);

        actual.Should().Be(expected);
    }
}
