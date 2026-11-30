namespace Reco.Api.Tests.Services;

public class MoodAnnotationTests
{
    private static OrchestrationHarness Harness() => new(useRealMoodAnnotations: true);

    [Theory]
    [InlineData("poetic",      "I'm in a poetic mood")]
    [InlineData("humorous",    "I'm feeling playful and humorous")]
    [InlineData("cosmic",      "I'm in a cosmic mood")]
    [InlineData("minimalist",  "I'm in a minimalist mood")]
    [InlineData("romantic",    "I'm feeling romantic")]
    [InlineData("chaotic",     "I'm in a chaotic mood")]
    [InlineData("noir",        "I'm in a noir mood")]
    [InlineData("psychedelic", "I'm in a psychedelic mood")]
    public async Task Non_normal_mood_prepends_annotation_to_prompt(string mood, string expectedFragment)
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("recommend some jazz", "gemini", mood);

        h.CapturedPrompt.Should().Contain(expectedFragment);
        h.CapturedPrompt.Should().Contain("recommend some jazz");
        h.CapturedPrompt.IndexOf(expectedFragment, StringComparison.Ordinal)
            .Should().BeLessThan(h.CapturedPrompt.IndexOf("recommend some jazz", StringComparison.Ordinal),
                "the mood annotation is prepended to the user prompt");
    }

    [Fact]
    public async Task Normal_mood_sends_prompt_without_annotation()
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("recommend some jazz", "gemini", "normal");

        h.CapturedPrompt.Should().Be("recommend some jazz");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UNKNOWN_MOOD_VALUE")]
    public async Task Null_empty_or_unknown_mood_sends_prompt_without_annotation(string? mood)
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("recommend some jazz", "gemini", mood);

        h.CapturedPrompt.Should().Be("recommend some jazz");
    }

    [Fact]
    public async Task Mood_annotation_is_case_insensitive()
    {
        var h = Harness();

        await h.CreateSut().GetRecommendationsAsync("recommend some jazz", "gemini", "POETIC");

        h.CapturedPrompt.Should().Contain("I'm in a poetic mood");
    }
}
