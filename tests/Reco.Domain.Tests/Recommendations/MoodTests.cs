using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class Mood : ValueObject
//   {
//       public static Mood Normal { get; }       // Name "normal"
//       public static Mood Poetic { get; }       // Name "poetic"
//       public static Mood Humorous { get; }     // Name "humorous"
//       public static Mood Cosmic { get; }       // Name "cosmic"
//       public static Mood Minimalist { get; }   // Name "minimalist"
//       public static Mood Romantic { get; }     // Name "romantic"
//       public static Mood Chaotic { get; }      // Name "chaotic"
//       public static Mood Noir { get; }         // Name "noir"
//       public static Mood Psychedelic { get; }  // Name "psychedelic"
//       public static IReadOnlyList<Mood> All { get; } // the 9 singletons, in the order above
//
//       // null/whitespace/"normal" (any case) -> Normal; known name (any case) -> singleton;
//       // unknown -> DomainException.
//       public static Mood From(string? value);
//       // Non-throwing: null/whitespace -> true + Normal; known -> true + singleton; unknown -> false + null.
//       public static bool TryFrom(string? value, out Mood? mood);
//
//       public string  Name                 { get; } // lowercase wire value (matches Angular Mood type)
//       public bool    IsNormal             { get; }
//       public string? AnnotationSettingKey { get; } // null for Normal; "MOOD_ANNOTATION_<NAME UPPER>" otherwise
//   }
//   Equality component: Name. Key format verified against AiPromptDefaults.MoodAnnotation*Key.
public class MoodTests
{
    public static TheoryData<string, string> NamesInMixedCase => new()
    {
        { "NORMAL", "normal" },
        { "Poetic", "poetic" },
        { "hUMOROUS", "humorous" },
        { "cosmic", "cosmic" },
        { "MiNiMaLiSt", "minimalist" },
        { "ROMANTIC", "romantic" },
        { "Chaotic", "chaotic" },
        { "nOiR", "noir" },
        { "PsychEdelic", "psychedelic" },
    };

    [Theory]
    [MemberData(nameof(NamesInMixedCase))]
    public void From_KnownNameInAnyCase_ReturnsMoodWithLowercaseName(string input, string expectedName)
    {
        Mood.From(input).Name.Should().Be(expectedName);
    }

    [Theory]
    [MemberData(nameof(NamesInMixedCase))]
    public void From_KnownName_ReturnsSingletonFromAll(string input, string expectedName)
    {
        var mood = Mood.From(input);

        Mood.All.Should().ContainSingle(m => m.Name == expectedName)
            .Which.Should().BeSameAs(mood);
    }

    [Fact]
    public void From_ReturnsTheStaticSingletons()
    {
        Mood.From("normal").Should().BeSameAs(Mood.Normal);
        Mood.From("POETIC").Should().BeSameAs(Mood.Poetic);
        Mood.From("humorous").Should().BeSameAs(Mood.Humorous);
        Mood.From("Cosmic").Should().BeSameAs(Mood.Cosmic);
        Mood.From("minimalist").Should().BeSameAs(Mood.Minimalist);
        Mood.From("romantic").Should().BeSameAs(Mood.Romantic);
        Mood.From("chaotic").Should().BeSameAs(Mood.Chaotic);
        Mood.From("NOIR").Should().BeSameAs(Mood.Noir);
        Mood.From("psychedelic").Should().BeSameAs(Mood.Psychedelic);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("normal")]
    [InlineData("Normal")]
    [InlineData("NORMAL")]
    public void From_NullWhitespaceOrNormal_ReturnsNormal(string? input)
    {
        Mood.From(input).Should().BeSameAs(Mood.Normal);
    }

    [Theory]
    [InlineData("angry")]
    [InlineData("poetical")]
    [InlineData("noir!")]
    public void From_Unknown_ThrowsDomainException(string input)
    {
        Action act = () => Mood.From(input);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void TryFrom_NullOrWhitespace_ReturnsTrueWithNormal(string? input)
    {
        var ok = Mood.TryFrom(input, out var mood);

        ok.Should().BeTrue();
        mood.Should().BeSameAs(Mood.Normal);
    }

    [Fact]
    public void TryFrom_Known_ReturnsTrueWithSingleton()
    {
        var ok = Mood.TryFrom("Romantic", out var mood);

        ok.Should().BeTrue();
        mood.Should().BeSameAs(Mood.Romantic);
    }

    [Fact]
    public void TryFrom_Unknown_ReturnsFalseWithNull()
    {
        var ok = Mood.TryFrom("angry", out var mood);

        ok.Should().BeFalse();
        mood.Should().BeNull();
    }

    [Fact]
    public void All_ContainsNineMoodsInDeclaredOrder()
    {
        Mood.All.Should().Equal(
            Mood.Normal, Mood.Poetic, Mood.Humorous, Mood.Cosmic, Mood.Minimalist,
            Mood.Romantic, Mood.Chaotic, Mood.Noir, Mood.Psychedelic);
    }

    [Fact]
    public void IsNormal_TrueOnlyForNormal()
    {
        Mood.Normal.IsNormal.Should().BeTrue();
        Mood.All.Where(m => !ReferenceEquals(m, Mood.Normal))
            .Should().HaveCount(8).And.OnlyContain(m => !m.IsNormal);
    }

    [Fact]
    public void AnnotationSettingKey_Normal_IsNull()
    {
        Mood.Normal.AnnotationSettingKey.Should().BeNull();
    }

    [Theory]
    [InlineData("poetic", "MOOD_ANNOTATION_POETIC")]
    [InlineData("humorous", "MOOD_ANNOTATION_HUMOROUS")]
    [InlineData("cosmic", "MOOD_ANNOTATION_COSMIC")]
    [InlineData("minimalist", "MOOD_ANNOTATION_MINIMALIST")]
    [InlineData("romantic", "MOOD_ANNOTATION_ROMANTIC")]
    [InlineData("chaotic", "MOOD_ANNOTATION_CHAOTIC")]
    [InlineData("noir", "MOOD_ANNOTATION_NOIR")]
    [InlineData("psychedelic", "MOOD_ANNOTATION_PSYCHEDELIC")]
    public void AnnotationSettingKey_NonNormal_MatchesLegacySettingKey(string name, string expectedKey)
    {
        Mood.From(name).AnnotationSettingKey.Should().Be(expectedKey);
    }

    [Fact]
    public void Equality_SameMood_AreEqual_DifferentMood_AreNotEqual()
    {
        (Mood.From("noir") == Mood.Noir).Should().BeTrue();
        Mood.Noir.Should().NotBe(Mood.Cosmic);
        (Mood.Noir != Mood.Cosmic).Should().BeTrue();
    }
}
