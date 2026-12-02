using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public static class PromptDefaults
//   {
//       // All copied VERBATIM from legacy Reco.Api.Services.AiPromptDefaults (drift guarded by
//       // tests/Reco.Api.Tests/Parity/DomainDefaultsParityTests.cs).
//       public const string RecommendationInstruction;  // == legacy RecommendationInstruction
//       public const string ResponseFormatAppendix;     // == legacy ResponseFormatAppendix (never stored in DB)
//       public const string DiscussResponseFormatAppendix; // Epic #65 FR-2.6 verbatim (never stored, NOT in All)
//       public const string DiarySystemInstruction;
//       public const string SessionMemoryInstruction;
//       public const string MoodAnnotationPoetic;   ... MoodAnnotationPsychedelic;   (8 constants)
//
//       // The 11 prompt defaults keyed by AppSettingKeys (RECOMMENDATION_INSTRUCTION, DIARY_SYSTEM_INSTRUCTION,
//       // SESSION_MEMORY_INSTRUCTION, and the 8 MOOD_ANNOTATION_* keys); OrdinalIgnoreCase comparer.
//       // ResponseFormatAppendix is NOT in All (legacy parity).
//       public static IReadOnlyDictionary<string, string> All { get; }
//   }
public class PromptDefaultsTests
{
    [Fact]
    public void ResponseFormatAppendix_IsVerbatimLegacyText()
    {
        const string expected =
            "\n\nFor each user request you must respond with a JSON object containing exactly two fields:\n" +
            "- \"narrative\": your recommendation text. Wrap every track title and artist name in **double asterisks** — " +
            "for example: **Kind of Blue** by **Miles Davis**.\n" +
            "- \"tracks\": an array of the specific tracks you mention in your narrative. Each track must have " +
            "\"title\", \"artist\", and optionally \"album\".\n" +
            "Return between {minTracks} and {maxTracks} tracks. Always return valid JSON and nothing else.";

        PromptDefaults.ResponseFormatAppendix.Should().Be(expected);
    }

    [Fact]
    public void DiscussResponseFormatAppendix_IsVerbatimEpicText()
    {
        const string expected =
            "\n\nFor each user request you must respond with a JSON object containing exactly two fields:\n" +
            "- \"narrative\": your conversational reply. Wrap any track title and artist name you mention in **double asterisks** — " +
            "for example: **Kind of Blue** by **Miles Davis**.\n" +
            "- \"tracks\": always an empty array ([]).\n" +
            "The user is in Discuss mode. Engage directly with their message and the active displayed recommendations. " +
            "Do NOT recommend new songs and ALWAYS return an empty `tracks` array (`[]`). " +
            "Always return valid JSON and nothing else.";

        PromptDefaults.DiscussResponseFormatAppendix.Should().Be(expected);
    }

    [Fact]
    public void DiscussResponseFormatAppendix_KeepsJsonSchemaAndDiscussDirective()
    {
        PromptDefaults.DiscussResponseFormatAppendix.Should()
            .Contain("The user is in Discuss mode. Engage directly with their message and the active displayed recommendations. " +
                     "Do NOT recommend new songs and ALWAYS return an empty `tracks` array (`[]`).")
            .And.Contain("\"narrative\"")
            .And.Contain("\"tracks\"")
            .And.Contain("**double asterisks**")
            .And.Contain("([])")
            .And.EndWith("Always return valid JSON and nothing else.");
    }

    [Fact]
    public void DiscussResponseFormatAppendix_HasNoTrackCountTokens()
    {
        PromptDefaults.DiscussResponseFormatAppendix.Should()
            .NotContain("{minTracks}")
            .And.NotContain("{maxTracks}");
    }

    [Fact]
    public void All_DoesNotContainDiscussResponseFormatAppendix()
    {
        PromptDefaults.All.Values.Should().NotContain(PromptDefaults.DiscussResponseFormatAppendix);
    }

    [Theory]
    [InlineData(PromptDefaults.MoodAnnotationPoetic, "I'm in a poetic mood — please respond with lyrical, flowing language.")]
    [InlineData(PromptDefaults.MoodAnnotationHumorous, "I'm feeling playful and humorous — bring some wit to your response.")]
    [InlineData(PromptDefaults.MoodAnnotationCosmic, "I'm in a cosmic mood — think vast, universal, and transcendent.")]
    [InlineData(PromptDefaults.MoodAnnotationMinimalist, "I'm in a minimalist mood — keep your response focused and stripped back.")]
    [InlineData(PromptDefaults.MoodAnnotationRomantic, "I'm feeling romantic — bring warmth, emotion, and longing to your reply.")]
    [InlineData(PromptDefaults.MoodAnnotationChaotic, "I'm in a chaotic mood — be bold, unpredictable, and eclectic.")]
    [InlineData(PromptDefaults.MoodAnnotationNoir, "I'm in a noir mood — keep things dark, brooding, and atmospheric.")]
    [InlineData(PromptDefaults.MoodAnnotationPsychedelic, "I'm in a psychedelic mood — go surreal, swirling, and mind-expanding.")]
    public void MoodAnnotation_IsVerbatimLegacyText(string actual, string expected)
    {
        actual.Should().Be(expected);
    }

    [Fact]
    public void RecommendationInstruction_EmbedsSessionMemoryInstructionVerbatim()
    {
        PromptDefaults.RecommendationInstruction.Should()
            .StartWith("You are an expert music discovery assistant. Write a warm, conversational paragraph")
            .And.EndWith(PromptDefaults.SessionMemoryInstruction);
        PromptDefaults.SessionMemoryInstruction.Should().StartWith("\n\nImportant: each user message");
    }

    [Fact]
    public void DiarySystemInstruction_StartsWithLegacyText()
    {
        PromptDefaults.DiarySystemInstruction.Should()
            .StartWith("You are a lyrical diarist writing in the voice of the listener. ")
            .And.EndWith("Write only the diary prose, nothing else.");
    }

    [Fact]
    public void All_ContainsTheElevenPromptDefaultsKeyedBySettingKeys()
    {
        PromptDefaults.All.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [AppSettingKeys.RecommendationInstruction] = PromptDefaults.RecommendationInstruction,
            [AppSettingKeys.DiarySystemInstruction] = PromptDefaults.DiarySystemInstruction,
            [AppSettingKeys.SessionMemoryInstruction] = PromptDefaults.SessionMemoryInstruction,
            [AppSettingKeys.MoodAnnotationPoetic] = PromptDefaults.MoodAnnotationPoetic,
            [AppSettingKeys.MoodAnnotationHumorous] = PromptDefaults.MoodAnnotationHumorous,
            [AppSettingKeys.MoodAnnotationCosmic] = PromptDefaults.MoodAnnotationCosmic,
            [AppSettingKeys.MoodAnnotationMinimalist] = PromptDefaults.MoodAnnotationMinimalist,
            [AppSettingKeys.MoodAnnotationRomantic] = PromptDefaults.MoodAnnotationRomantic,
            [AppSettingKeys.MoodAnnotationChaotic] = PromptDefaults.MoodAnnotationChaotic,
            [AppSettingKeys.MoodAnnotationNoir] = PromptDefaults.MoodAnnotationNoir,
            [AppSettingKeys.MoodAnnotationPsychedelic] = PromptDefaults.MoodAnnotationPsychedelic,
        });
    }

    [Fact]
    public void All_DoesNotContainResponseFormatAppendix()
    {
        PromptDefaults.All.Values.Should().NotContain(PromptDefaults.ResponseFormatAppendix);
    }

    [Fact]
    public void All_LookupIsCaseInsensitive()
    {
        PromptDefaults.All["mood_annotation_noir"].Should().Be(PromptDefaults.MoodAnnotationNoir);
    }

    [Fact]
    public void All_HasAnAnnotationForEveryNonNormalMood()
    {
        foreach (var mood in Mood.All.Where(m => !m.IsNormal))
        {
            PromptDefaults.All.Should().ContainKey(mood.AnnotationSettingKey!);
        }
    }
}
