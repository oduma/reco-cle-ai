// Contract under test (Sub-Issue #32): ClementineLaunchResult.Success / Failure(error);
// Failure rejects a null/empty/whitespace reason.
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.Tests.Models;

public class ClementineLaunchResultTests
{
    [Fact]
    public void Success_IsSuccessfulWithoutError()
    {
        var result = ClementineLaunchResult.Success;

        result.IsSuccess.Should().BeTrue();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Success_IsASingleton()
    {
        ClementineLaunchResult.Success.Should().BeSameAs(ClementineLaunchResult.Success);
    }

    [Fact]
    public void Failure_IsUnsuccessfulAndKeepsTheReason()
    {
        var result = ClementineLaunchResult.Failure("File not found.");

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("File not found.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Failure_WithABlankReason_Throws(string? error)
    {
        var act = () => ClementineLaunchResult.Failure(error!);

        act.Should().Throw<ArgumentException>().WithParameterName("error");
    }

    [Fact]
    public void Failures_WithTheSameReason_AreEqual()
    {
        var left = ClementineLaunchResult.Failure("boom");
        var right = ClementineLaunchResult.Failure("boom");

        left.Should().Be(right);
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Failure_IsNotEqualToSuccessOrToADifferentFailure()
    {
        var failure = ClementineLaunchResult.Failure("boom");

        failure.Should().NotBe(ClementineLaunchResult.Success);
        failure.Should().NotBe(ClementineLaunchResult.Failure("bang"));
    }
}
