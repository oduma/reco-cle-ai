using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations, Epic #65 FR-1):
//   public sealed class ChatMode : ValueObject
//   {
//       public static ChatMode Recommend { get; }            // Value "recommend", IsDiscuss false
//       public static ChatMode Discuss   { get; }            // Value "discuss",   IsDiscuss true
//       public static IReadOnlyList<ChatMode> All { get; }   // [Recommend, Discuss]
//       public string Value     { get; }
//       public bool   IsDiscuss { get; }
//       // null/blank -> true + Recommend; trimmed, case-insensitive match -> true + mode;
//       // anything else -> false + null.
//       public static bool TryFrom(string? value, out ChatMode? mode);
//       // TryFrom result, or DomainException($"Unknown chat mode '{value}'.").
//       public static ChatMode From(string? value);
//       public override string ToString(); // Value
//   }
//   Equality component: Value.
public class ChatModeTests
{
    [Fact]
    public void Recommend_HasWireValueAndIsNotDiscuss()
    {
        ChatMode.Recommend.Value.Should().Be("recommend");
        ChatMode.Recommend.IsDiscuss.Should().BeFalse();
    }

    [Fact]
    public void Discuss_HasWireValueAndIsDiscuss()
    {
        ChatMode.Discuss.Value.Should().Be("discuss");
        ChatMode.Discuss.IsDiscuss.Should().BeTrue();
    }

    [Fact]
    public void All_ContainsRecommendThenDiscuss()
    {
        ChatMode.All.Should().Equal(ChatMode.Recommend, ChatMode.Discuss);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("recommend")]
    [InlineData("RECOMMEND")]
    [InlineData(" recommend ")]
    public void TryFrom_NullBlankOrRecommend_ReturnsTrueAndRecommend(string? value)
    {
        ChatMode.TryFrom(value, out var mode).Should().BeTrue();
        mode.Should().BeSameAs(ChatMode.Recommend);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("recommend")]
    [InlineData("RECOMMEND")]
    [InlineData(" recommend ")]
    public void From_NullBlankOrRecommend_ReturnsRecommend(string? value)
    {
        ChatMode.From(value).Should().BeSameAs(ChatMode.Recommend);
    }

    [Theory]
    [InlineData("discuss")]
    [InlineData("DISCUSS")]
    [InlineData(" discuss ")]
    public void TryFrom_Discuss_ReturnsTrueAndDiscuss(string value)
    {
        ChatMode.TryFrom(value, out var mode).Should().BeTrue();
        mode.Should().BeSameAs(ChatMode.Discuss);
    }

    [Theory]
    [InlineData("discuss")]
    [InlineData("DISCUSS")]
    [InlineData(" discuss ")]
    public void From_Discuss_ReturnsDiscuss(string value)
    {
        ChatMode.From(value).Should().BeSameAs(ChatMode.Discuss);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("discussion")]
    public void TryFrom_Unknown_ReturnsFalseAndNull(string value)
    {
        ChatMode.TryFrom(value, out var mode).Should().BeFalse();
        mode.Should().BeNull();
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("discussion")]
    public void From_Unknown_ThrowsDomainException(string value)
    {
        var act = () => ChatMode.From(value);

        act.Should().Throw<DomainException>().WithMessage($"Unknown chat mode '{value}'.");
    }

    [Fact]
    public void From_Invalid_ThrowsWithExactMessage()
    {
        var act = () => ChatMode.From("invalid");

        act.Should().Throw<DomainException>().Which.Message.Should().Be("Unknown chat mode 'invalid'.");
    }

    [Fact]
    public void Equality_ByValue()
    {
        ChatMode.Recommend.Should().Be(ChatMode.From("RECOMMEND"));
        (ChatMode.Recommend == ChatMode.From(" recommend ")).Should().BeTrue();
        ChatMode.Recommend.Should().NotBe(ChatMode.Discuss);
        (ChatMode.Recommend != ChatMode.Discuss).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_MatchesForEqualValues()
    {
        ChatMode.From("DISCUSS").GetHashCode().Should().Be(ChatMode.Discuss.GetHashCode());
        ChatMode.From(null).GetHashCode().Should().Be(ChatMode.Recommend.GetHashCode());
    }

    [Fact]
    public void ToString_ReturnsValue()
    {
        ChatMode.Recommend.ToString().Should().Be("recommend");
        ChatMode.Discuss.ToString().Should().Be(ChatMode.Discuss.Value);
    }
}
