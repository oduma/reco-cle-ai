using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public sealed class PromptSetName : ValueObject
//   {
//       public static PromptSetName Default { get; }        // Value "Default" (legacy PromptSetService.DefaultName)
//       public static PromptSetName Create(string? value);  // null/blank -> DomainException; trimmed, casing preserved
//       public string Value { get; }
//       public override string ToString(); // == Value
//   }
//   Equality and hash: ordinal case-insensitive on Value.
public class PromptSetNameTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Create_Blank_ThrowsDomainException(string? value)
    {
        Action act = () => PromptSetName.Create(value);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_TrimsAndPreservesCasing()
    {
        var name = PromptSetName.Create("  Late Night Jazz ");

        name.Value.Should().Be("Late Night Jazz");
        name.ToString().Should().Be("Late Night Jazz");
    }

    [Fact]
    public void Default_IsDefault()
    {
        PromptSetName.Default.Value.Should().Be("Default");
        PromptSetName.Default.Should().Be(PromptSetName.Create("default"));
    }

    [Fact]
    public void Equality_IsOrdinalCaseInsensitive()
    {
        var a = PromptSetName.Create("Jazz");
        var b = PromptSetName.Create("JAZZ ");

        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
        (a != PromptSetName.Create("Rock")).Should().BeTrue();
    }
}
