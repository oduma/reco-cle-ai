// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #49, Epic #3 FR-1.1 - FR-1.4):
//   GetRecommendationsCommandHandler resolves the prompt set (explicit -> ACTIVE_PROMPT_SET_NAME ->
//   "Default" -> in-memory default), builds the system instruction from RECOMMENDATION_MIN/MAX_TRACKS
//   (invalid -> 10/20), assembles session context only when UseSession, and composes the enriched prompt:
//     with preamble:    "{preamble}\n\n{env}{noRepeat}{avoid}{mood}My question: {prompt}"
//     without preamble: "{env}{noRepeat}{avoid}{mood}{prompt}"
// Ported from legacy MoodAnnotationTests and ProviderRoutingTests (system instruction forwarding).
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.SessionHistory;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.Recommendations.RecommendationsHarness;

namespace Reco.Application.Tests.Recommendations;

public class GetRecommendationsPromptTests
{
    private const string NoRepeatHeader =
        "You have already recommended the following tracks recently — do not suggest them again:\n";

    private const string AvoidHeader =
        "The following artists are on the user's permanent avoid list — do not recommend any track by these artists under any circumstances:\n";

    private readonly RecommendationsHarness _h = new();

    // ── Prompt set resolution ─────────────────────────────────────────────

    [Fact]
    public async Task ExplicitPromptSet_IsUsedAndForwardedToSessionLog()
    {
        _h.GivenPromptSet("Jazz", useSession: true, template: "Jazz only {minTracks}");
        _h.GivenActiveName("Rock");
        _h.GivenPromptSet("Rock", useSession: true, template: "Rock only");

        await _h.SendAsync(promptSetName: " Jazz ");

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(template: "Jazz only {minTracks}"));
        await _h.Sessions.Received(1).GetActiveEventsAsync("Jazz", Arg.Any<CancellationToken>());
        _h.AddedEvents.Should().OnlyContain(e => e.PromptSetName == "Jazz");
        await _h.Sessions.Received(1).AssignOpenEventsToBlockAsync(AiReplyId, "Jazz", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExplicitPromptSet_NotFound_FallsBackToActive()
    {
        _h.GivenNoPromptSet("Missing");
        _h.GivenActiveName("Rock");
        _h.GivenPromptSet("Rock", useSession: true, template: "Rock only");

        await _h.SendAsync(promptSetName: "Missing");

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(template: "Rock only"));
        _h.AddedEvents.Should().OnlyContain(e => e.PromptSetName == "Rock");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankExplicitName_UsesActivePromptSet(string? explicitName)
    {
        _h.GivenActiveName("Rock");
        _h.GivenPromptSet("Rock", useSession: true, template: "Rock only");

        await _h.SendAsync(promptSetName: explicitName);

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(template: "Rock only"));
        _h.AddedEvents.Should().OnlyContain(e => e.PromptSetName == "Rock");
    }

    [Fact]
    public async Task ActiveNameUsesCanonicalStoredCasing()
    {
        _h.GivenActiveName("rock");
        _h.GivenPromptSet("Rock", useSession: true);

        await _h.SendAsync();

        _h.AddedEvents.Should().OnlyContain(e => e.PromptSetName == "Rock");
    }

    [Fact]
    public async Task ActiveNotFound_FallsBackToDefault()
    {
        _h.GivenActiveName("Gone");
        _h.GivenNoPromptSet("Gone");
        _h.GivenPromptSet("Default", useSession: true, template: "Stored default");

        await _h.SendAsync();

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(template: "Stored default"));
        _h.AddedEvents.Should().OnlyContain(e => e.PromptSetName == "Default");
    }

    [Fact]
    public async Task NoActiveSetting_UsesDefaultAndLooksItUpOnce()
    {
        _h.GivenActiveName(null);

        await _h.SendAsync();

        await _h.PromptSets.Received(1).GetByNameAsync(PromptSetName.Default, Arg.Any<CancellationToken>());
        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction());
    }

    [Fact]
    public async Task NothingStored_UsesInMemoryDefaultWithSession()
    {
        _h.GivenNoPromptSet("Default");
        _h.GivenActiveEvents(SessionEvent.CreateUserChat(1, Earlier, "Default", "earlier question"));

        await _h.SendAsync();

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(template: PromptDefaults.RecommendationInstruction));
        await _h.Sessions.Received(1).GetActiveEventsAsync("Default", Arg.Any<CancellationToken>());
        _h.GeminiPrompt().Should().EndWith("My question: jazz");
        _h.AddedEvents.Should().OnlyContain(e => e.PromptSetName == "Default");
    }

    // ── Track count range ─────────────────────────────────────────────────

    [Fact]
    public async Task ValidMinMax_AreSubstituted()
    {
        _h.GivenInt(AppSettingKeys.RecommendationMinTracks, 3);
        _h.GivenInt(AppSettingKeys.RecommendationMaxTracks, 3);

        await _h.SendAsync();

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(3, 3));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-5, 20)]
    [InlineData(12, 11)]
    public async Task InvalidMinMax_FallBackTo10And20(int min, int max)
    {
        _h.GivenInt(AppSettingKeys.RecommendationMinTracks, min);
        _h.GivenInt(AppSettingKeys.RecommendationMaxTracks, max);

        await _h.SendAsync();

        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction(10, 20));
    }

    // ── Session context ───────────────────────────────────────────────────

    [Fact]
    public async Task UseSession_PassesHistoryAndPreamble()
    {
        var earlierChat = SessionEvent.CreateUserChat(1, Earlier, "Default", "something mellow");
        var earlierReply = SessionEvent.CreateAiReply(2, Earlier.AddMinutes(1), "Default", "Try Bill Evans.");
        _h.GivenActiveEvents(earlierChat, earlierReply);
        var expected = await new SessionContextAssembler(_h.Sessions, _h.Settings, _h.Clock).AssembleAsync("Default");

        await _h.SendAsync();

        var args = _h.GeminiArgs();
        args[0].Should().Be($"{expected.Preamble}\n\nMy question: jazz");
        ((IReadOnlyList<ConversationMessage>)args[1]!).Should().Equal(expected.History);
    }

    [Fact]
    public async Task UseSessionFalse_SkipsContextButStillLogsChat()
    {
        _h.GivenPromptSet("Default", useSession: false);
        _h.GivenActiveEvents(SessionEvent.CreateUserChat(1, Earlier, "Default", "ignored"));

        await _h.SendAsync();

        await _h.Sessions.DidNotReceiveWithAnyArgs().GetActiveEventsAsync(default!, default);
        _h.GeminiPrompt().Should().Be("jazz");
        ((IReadOnlyList<ConversationMessage>)_h.GeminiArgs()[1]!).Should().BeEmpty();
        _h.AddedEvents.Should().Contain(e => e.EventType == SessionEventType.UserChat && e.Content == "jazz");
    }

    [Fact]
    public async Task EmptySessionLog_ProducesNoPreamble()
    {
        await _h.SendAsync();

        _h.GeminiPrompt().Should().Be("jazz");
    }

    // ── No-repeat and avoid blocks ────────────────────────────────────────

    [Fact]
    public async Task RecentHistory_AddsNoRepeatBlock()
    {
        _h.GivenRecentHistory(Track("Blue in Green", "Miles Davis"), Track("Naima", "John Coltrane"));

        await _h.SendAsync();

        await _h.History.Received(1).GetRecentAsync(100, Arg.Any<CancellationToken>());
        _h.GeminiPrompt().Should().Be(
            NoRepeatHeader + "- Miles Davis — Blue in Green\n- John Coltrane — Naima\n\njazz");
    }

    [Fact]
    public async Task AvoidedArtists_AddAvoidBlock()
    {
        _h.GivenString(AppSettingKeys.AvoidedArtists, "Kenny G\r\n\n  Nickelback \nkenny g");

        await _h.SendAsync();

        _h.GeminiPrompt().Should().Be(AvoidHeader + "- Kenny G\n- Nickelback\n\njazz");
    }

    [Fact]
    public async Task NoHistoryAndNoAvoidedArtists_AddNoBlocks()
    {
        await _h.SendAsync();

        _h.GeminiPrompt().Should().NotContain("recommended the following").And.NotContain("avoid list");
    }

    // ── Mood annotation ───────────────────────────────────────────────────

    [Theory]
    [InlineData("poetic", "I'm in a poetic mood")]
    [InlineData("humorous", "I'm feeling playful and humorous")]
    [InlineData("cosmic", "I'm in a cosmic mood")]
    [InlineData("minimalist", "I'm in a minimalist mood")]
    [InlineData("romantic", "I'm feeling romantic")]
    [InlineData("chaotic", "I'm in a chaotic mood")]
    [InlineData("noir", "I'm in a noir mood")]
    [InlineData("psychedelic", "I'm in a psychedelic mood")]
    public async Task NonNormalMood_PrependsDefaultAnnotation(string mood, string expectedFragment)
    {
        await _h.SendAsync(mood: mood);

        var annotation = PromptDefaults.All["MOOD_ANNOTATION_" + mood.ToUpperInvariant()];
        annotation.Should().StartWith(expectedFragment);
        _h.GeminiPrompt().Should().Be($"{annotation}\n\njazz");
    }

    [Fact]
    public async Task MoodAnnotation_IsCaseInsensitive()
    {
        await _h.SendAsync(mood: "NoIr");

        _h.GeminiPrompt().Should().Be($"{PromptDefaults.MoodAnnotationNoir}\n\njazz");
        _h.AddedEvents.Single(e => e.EventType == SessionEventType.UserChat).Mood.Should().Be(Mood.Noir);
    }

    [Fact]
    public async Task MoodAnnotation_UsesStoredSettingOverDefault()
    {
        _h.GivenString(AppSettingKeys.MoodAnnotationPoetic, "Speak in verse.");

        await _h.SendAsync(mood: "poetic");

        _h.GeminiPrompt().Should().Be("Speak in verse.\n\njazz");
    }

    [Fact]
    public async Task WhitespaceAnnotation_ProducesNoAnnotation()
    {
        _h.GivenString(AppSettingKeys.MoodAnnotationPoetic, "   ");

        await _h.SendAsync(mood: "poetic");

        _h.GeminiPrompt().Should().Be("jazz");
        _h.AddedEvents.Single(e => e.EventType == SessionEventType.UserChat).Mood.Should().Be(Mood.Poetic);
    }

    [Fact]
    public async Task NormalMood_ProducesNoAnnotationAndLogsNormal()
    {
        await _h.SendAsync(mood: "Normal");

        _h.GeminiPrompt().Should().Be("jazz");
        _h.AddedEvents.Single(e => e.EventType == SessionEventType.UserChat).Mood.Should().Be(Mood.Normal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UNKNOWN_MOOD_VALUE")]
    public async Task NullBlankOrUnknownMood_ProducesNoAnnotationAndLogsNullMood(string? mood)
    {
        await _h.SendAsync(mood: mood);

        _h.GeminiPrompt().Should().Be("jazz");
        _h.AddedEvents.Single(e => e.EventType == SessionEventType.UserChat).Mood.Should().BeNull();
    }

    // ── Environmental context ─────────────────────────────────────────────

    [Theory]
    [InlineData("  I am in Lisbon, Portugal. ", " It is raining. ", "I am in Lisbon, Portugal. It is raining.\n\njazz")]
    [InlineData("I am in Lisbon.", null, "I am in Lisbon.\n\njazz")]
    [InlineData("   ", "It is sunny.", "It is sunny.\n\njazz")]
    [InlineData(null, "  ", "jazz")]
    [InlineData(null, null, "jazz")]
    public async Task EnvironmentLine_TrimsAndJoinsParts(string? location, string? weather, string expected)
    {
        await _h.SendAsync(location: location, weather: weather);

        _h.GeminiPrompt().Should().Be(expected);
    }

    // ── Exact final format ────────────────────────────────────────────────

    [Fact]
    public async Task FullPrompt_WithoutPreamble_HasExactFormat()
    {
        _h.GivenPromptSet("Default", useSession: false);
        _h.GivenRecentHistory(Track("Naima", "John Coltrane"));
        _h.GivenString(AppSettingKeys.AvoidedArtists, "Kenny G");

        var result = await _h.SendAsync(prompt: "late night", mood: "noir", location: "In Oslo.", weather: "Snowing.");

        result.Mode.Should().Be(ChatMode.Recommend);
        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction());
        _h.GeminiPrompt().Should().Be(
            "In Oslo. Snowing.\n\n"
            + NoRepeatHeader + "- John Coltrane — Naima\n\n"
            + AvoidHeader + "- Kenny G\n\n"
            + PromptDefaults.MoodAnnotationNoir + "\n\n"
            + "late night");
    }

    [Fact]
    public async Task FullPrompt_WithPreamble_HasExactFormat()
    {
        _h.GivenActiveEvents(SessionEvent.CreateUserChat(1, Earlier, "Default", "hello"));
        _h.GivenRecentHistory(Track("Naima", "John Coltrane"));
        _h.GivenString(AppSettingKeys.AvoidedArtists, "Kenny G");
        var preamble = (await new SessionContextAssembler(_h.Sessions, _h.Settings, _h.Clock).AssembleAsync("Default")).Preamble;

        var result = await _h.SendAsync(prompt: "late night", mood: "noir", location: "In Oslo.", weather: "Snowing.");

        result.Mode.Should().Be(ChatMode.Recommend);
        _h.GeminiPrompt().Should().Be(
            preamble + "\n\n"
            + "In Oslo. Snowing.\n\n"
            + NoRepeatHeader + "- John Coltrane — Naima\n\n"
            + AvoidHeader + "- Kenny G\n\n"
            + PromptDefaults.MoodAnnotationNoir + "\n\n"
            + "My question: late night");
    }
}
