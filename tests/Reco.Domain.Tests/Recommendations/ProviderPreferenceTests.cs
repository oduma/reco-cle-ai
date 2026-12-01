using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class ProviderPreference : ValueObject
//   {
//       public static ProviderPreference Gemini       { get; } // Value "gemini",        IsLocal false
//       public static ProviderPreference InnerWhisper { get; } // Value "inner-whisper", IsLocal true
//       public static ProviderPreference InnerShout   { get; } // Value "inner-shout",   IsLocal true
//       public string Value   { get; } // wire string
//       public bool   IsLocal { get; }
//       // Mirrors RecommendationOrchestrationService routing: string.Equals(value, "inner-whisper"/
//       // "inner-shout", StringComparison.OrdinalIgnoreCase) with NO trimming; anything else
//       // (null, blank, unknown, padded) -> Gemini. Always returns one of the three singletons.
//       public static ProviderPreference From(string? value);
//   }
//   Equality component: Value.
public class ProviderPreferenceTests
{
    [Fact]
    public void Gemini_HasWireValueAndIsNotLocal()
    {
        ProviderPreference.Gemini.Value.Should().Be("gemini");
        ProviderPreference.Gemini.IsLocal.Should().BeFalse();
    }

    [Fact]
    public void InnerWhisper_HasWireValueAndIsLocal()
    {
        ProviderPreference.InnerWhisper.Value.Should().Be("inner-whisper");
        ProviderPreference.InnerWhisper.IsLocal.Should().BeTrue();
    }

    [Fact]
    public void InnerShout_HasWireValueAndIsLocal()
    {
        ProviderPreference.InnerShout.Value.Should().Be("inner-shout");
        ProviderPreference.InnerShout.IsLocal.Should().BeTrue();
    }

    [Theory]
    [InlineData("gemini")]
    [InlineData("GEMINI")]
    public void From_Gemini_ReturnsGemini(string value)
    {
        ProviderPreference.From(value).Should().BeSameAs(ProviderPreference.Gemini);
    }

    [Theory]
    [InlineData("inner-whisper")]
    [InlineData("Inner-Whisper")]
    [InlineData("INNER-WHISPER")]
    public void From_InnerWhisper_CaseInsensitive_ReturnsInnerWhisper(string value)
    {
        ProviderPreference.From(value).Should().BeSameAs(ProviderPreference.InnerWhisper);
    }

    [Theory]
    [InlineData("inner-shout")]
    [InlineData("Inner-Shout")]
    [InlineData("INNER-SHOUT")]
    public void From_InnerShout_CaseInsensitive_ReturnsInnerShout(string value)
    {
        ProviderPreference.From(value).Should().BeSameAs(ProviderPreference.InnerShout);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ollama")]
    [InlineData("inner")]
    [InlineData("inner_whisper")]
    [InlineData(" inner-whisper ")] // legacy routing does not trim -> falls through to Gemini
    [InlineData("inner-shout\n")]
    public void From_NullBlankUnknownOrPadded_DefaultsToGemini(string? value)
    {
        ProviderPreference.From(value).Should().BeSameAs(ProviderPreference.Gemini);
    }

    [Fact]
    public void Equality_ByValue()
    {
        (ProviderPreference.From("inner-shout") == ProviderPreference.InnerShout).Should().BeTrue();
        ProviderPreference.InnerShout.Should().NotBe(ProviderPreference.InnerWhisper);
        ProviderPreference.Gemini.Should().NotBe(ProviderPreference.InnerWhisper);
    }
}
