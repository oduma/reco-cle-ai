// Contract under test (Sub-Issue #32): ConversationMessage.Create(role, content);
// role must be exactly "user" or "model", content must be non-blank and is kept unmodified.
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.Tests.Models;

public class ConversationMessageTests
{
    [Fact]
    public void RoleConstants_MatchTheProviderNeutralVocabulary()
    {
        ConversationMessage.UserRole.Should().Be("user");
        ConversationMessage.ModelRole.Should().Be("model");
    }

    [Theory]
    [InlineData("user")]
    [InlineData("model")]
    public void Create_WithAValidRole_RoundTripsRoleAndContent(string role)
    {
        var message = ConversationMessage.Create(role, "  keep my spacing  ");

        message.Role.Should().Be(role);
        message.Content.Should().Be("  keep my spacing  ");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("assistant")]
    [InlineData("User")]
    [InlineData(" user")]
    public void Create_WithAnInvalidRole_Throws(string? role)
    {
        var act = () => ConversationMessage.Create(role!, "content");

        act.Should().Throw<ArgumentException>().WithParameterName("role");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Create_WithBlankContent_Throws(string? content)
    {
        var act = () => ConversationMessage.Create(ConversationMessage.UserRole, content!);

        act.Should().Throw<ArgumentException>().WithParameterName("content");
    }

    [Fact]
    public void Messages_WithEqualValues_AreEqual()
    {
        var left = ConversationMessage.Create("model", "hello");
        var right = ConversationMessage.Create("model", "hello");

        left.Should().Be(right);
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Messages_WithDifferentRoles_AreNotEqual()
    {
        ConversationMessage.Create("user", "hello").Should().NotBe(ConversationMessage.Create("model", "hello"));
    }
}
