using System.Reflection;
using ConCal.Configuration;
using Microsoft.Extensions.Configuration;

namespace ConCal.Tests.Configuration;

/// <summary>Issue #101 / Epic #94 FR-4, AC-6: GEMINI_API_KEY startup guard (design decision D5).</summary>
public class GeminiApiKeyGuardTests
{
    private const string ExpectedMessage =
        "The GEMINI_API_KEY environment variable is not set or is empty. Set GEMINI_API_KEY in the environment (it is never read from appsettings.json) and run ConCal again.";

    private const string Sentinel = "SENTINEL-KEY-7f3c9a1e-do-not-leak";

    private static (GeminiApiKeyGuard Guard, IEnvironmentVariableProvider Provider) CreateGuard(string? value)
    {
        var provider = Substitute.For<IEnvironmentVariableProvider>();
        provider.GetEnvironmentVariable(Arg.Any<string>()).Returns(value);
        return (new GeminiApiKeyGuard(provider), provider);
    }

    // ---------------------------------------------------------------- shape

    [Fact]
    public void EnvironmentVariableName_IsGeminiApiKey()
    {
        GeminiApiKeyGuard.EnvironmentVariableName.Should().Be("GEMINI_API_KEY");
    }

    [Fact]
    public void Implements_IGeminiApiKeyGuard()
    {
        CreateGuard("abc").Guard.Should().BeAssignableTo<IGeminiApiKeyGuard>();
    }

    [Fact]
    public void Constructor_NullProvider_ThrowsArgumentNullException()
    {
        var act = () => new GeminiApiKeyGuard(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("provider");
    }

    [Fact]
    public void Constructors_TakeNoConfigurationDependency()
    {
        var parameterTypes = typeof(GeminiApiKeyGuard)
            .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType)
            .ToList();

        parameterTypes.Should().NotBeEmpty();
        parameterTypes.Should().NotContain(t => typeof(IConfiguration).IsAssignableFrom(t));
        parameterTypes.Should().OnlyContain(t => t == typeof(IEnvironmentVariableProvider));
    }

    [Fact]
    public void Fields_HoldNoConfigurationDependency()
    {
        typeof(GeminiApiKeyGuard)
            .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            .Select(f => f.FieldType)
            .Should().NotContain(t => typeof(IConfiguration).IsAssignableFrom(t));
    }

    // ---------------------------------------------------------------- missing / blank

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void GetRequiredApiKey_MissingOrBlank_ThrowsWithExactActionableMessage(string? value)
    {
        var (guard, _) = CreateGuard(value);

        var act = () => guard.GetRequiredApiKey();

        act.Should().ThrowExactly<MissingGeminiApiKeyException>().WithMessage(ExpectedMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void GetRequiredApiKey_MissingOrBlank_ExceptionIsInvalidOperationException(string? value)
    {
        var (guard, _) = CreateGuard(value);

        var act = () => guard.GetRequiredApiKey();

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(ExpectedMessage);
    }

    // ---------------------------------------------------------------- present

    [Fact]
    public void GetRequiredApiKey_PaddedValue_ReturnsTrimmedKey()
    {
        var (guard, _) = CreateGuard("  abc123  ");

        guard.GetRequiredApiKey().Should().Be("abc123");
    }

    [Fact]
    public void GetRequiredApiKey_UnpaddedValue_ReturnsValueUnchanged()
    {
        var (guard, _) = CreateGuard("abc123");

        guard.GetRequiredApiKey().Should().Be("abc123");
    }

    // ---------------------------------------------------------------- provider interaction

    [Fact]
    public void GetRequiredApiKey_Success_ReadsOnlyGeminiApiKeyExactlyOnce()
    {
        var (guard, provider) = CreateGuard("abc123");

        guard.GetRequiredApiKey();

        provider.Received(1).GetEnvironmentVariable("GEMINI_API_KEY");
        provider.Received(1).GetEnvironmentVariable(Arg.Any<string>());
        provider.DidNotReceive().GetEnvironmentVariable(Arg.Is<string>(n => n != "GEMINI_API_KEY"));
    }

    [Fact]
    public void GetRequiredApiKey_Failure_ReadsOnlyGeminiApiKeyExactlyOnce()
    {
        var (guard, provider) = CreateGuard(null);

        var act = () => guard.GetRequiredApiKey();

        act.Should().Throw<MissingGeminiApiKeyException>();
        provider.Received(1).GetEnvironmentVariable("GEMINI_API_KEY");
        provider.Received(1).GetEnvironmentVariable(Arg.Any<string>());
        provider.DidNotReceive().GetEnvironmentVariable(Arg.Is<string>(n => n != "GEMINI_API_KEY"));
    }

    [Fact]
    public void Constructor_DoesNotReadEnvironment()
    {
        var provider = Substitute.For<IEnvironmentVariableProvider>();

        _ = new GeminiApiKeyGuard(provider);

        provider.DidNotReceiveWithAnyArgs().GetEnvironmentVariable(default!);
    }

    // ---------------------------------------------------------------- secret safety

    [Fact]
    public void GetRequiredApiKey_SentinelOnlyOnSecondCall_ExceptionNeverCarriesSentinel()
    {
        var provider = Substitute.For<IEnvironmentVariableProvider>();
        provider.GetEnvironmentVariable(Arg.Any<string>()).Returns("   ", $"   {Sentinel}   ");
        var guard = new GeminiApiKeyGuard(provider);

        var act = () => guard.GetRequiredApiKey();

        var exception = act.Should().ThrowExactly<MissingGeminiApiKeyException>().Which;
        provider.Received(1).GetEnvironmentVariable(Arg.Any<string>());
        AssertCarriesNoSecret(exception, Sentinel);
    }

    [Fact]
    public void GetRequiredApiKey_SentinelAfterBlankRead_SecondGuardCallReturnsTrimmedSentinel()
    {
        // Proves the guard re-reads per call rather than caching a previous blank value,
        // and that the sentinel scenario above is genuinely observable when the key exists.
        var provider = Substitute.For<IEnvironmentVariableProvider>();
        provider.GetEnvironmentVariable(Arg.Any<string>()).Returns("   ", $"   {Sentinel}   ");
        var guard = new GeminiApiKeyGuard(provider);

        var first = () => guard.GetRequiredApiKey();
        var exception = first.Should().Throw<MissingGeminiApiKeyException>().Which;

        guard.GetRequiredApiKey().Should().Be(Sentinel);
        AssertCarriesNoSecret(exception, Sentinel);
    }

    private static void AssertCarriesNoSecret(Exception exception, string secret)
    {
        exception.Message.Should().NotContain(secret);
        exception.ToString().Should().NotContain(secret);
        exception.Data.Count.Should().Be(0);
        foreach (System.Collections.DictionaryEntry entry in exception.Data)
        {
            (entry.Key?.ToString() ?? string.Empty).Should().NotContain(secret);
            (entry.Value?.ToString() ?? string.Empty).Should().NotContain(secret);
        }
        exception.InnerException.Should().BeNull();
    }
}
