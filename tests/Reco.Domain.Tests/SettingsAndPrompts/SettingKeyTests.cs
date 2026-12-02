using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public sealed class SettingKey : ValueObject
//   {
//       public static SettingKey Create(string? value); // null/blank -> DomainException; trimmed, casing preserved
//       public string Value    { get; }
//       // true only for GEMINI_API_KEY (ordinal case-insensitive), false otherwise (Epic #83: LASTFM_API_KEY is no longer a secret).
//       public bool   IsSecret { get; }
//       public override string ToString(); // == Value
//   }
//   Equality and hash: ordinal case-insensitive on Value.
public class SettingKeyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Blank_ThrowsDomainException(string? value)
    {
        Action act = () => SettingKey.Create(value);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_TrimsAndPreservesCasing()
    {
        var key = SettingKey.Create("  Gemini_Model \t");

        key.Value.Should().Be("Gemini_Model");
        key.ToString().Should().Be("Gemini_Model");
    }

    [Theory]
    [InlineData("GEMINI_API_KEY")]
    [InlineData("gemini_api_key")]
    [InlineData(" Gemini_Api_Key ")]
    public void IsSecret_GeminiApiKey_IsSecretInAnyCase(string value)
    {
        SettingKey.Create(value).IsSecret.Should().BeTrue();
    }

    [Theory]
    [InlineData("GEMINI_MODEL")]
    [InlineData("LASTFM_BASE_URL")]
    [InlineData("LASTFM_API_KEY")]
    [InlineData(" LastFm_Api_Key ")]
    [InlineData("DEEZER_BASE_URL")]
    [InlineData("CLEMENTINE_DB_PATH")]
    [InlineData("AVOIDED_ARTISTS")]
    public void IsSecret_OtherKeys_AreNotSecret(string value)
    {
        SettingKey.Create(value).IsSecret.Should().BeFalse();
    }

    [Fact]
    public void Equality_IsOrdinalCaseInsensitive()
    {
        var a = SettingKey.Create("GEMINI_MODEL");
        var b = SettingKey.Create(" gemini_model ");

        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
        (a != SettingKey.Create("OLLAMA_BASE_URL")).Should().BeTrue();
    }
}
