using System.Reflection;
using ConCal.Configuration;

namespace ConCal.Tests.Configuration;

/// <summary>Issue #101 / Epic #94 FR-4, AC-6: the missing-key exception is actionable and secret-free.</summary>
public class MissingGeminiApiKeyExceptionTests
{
    private const string ExpectedMessage =
        "The GEMINI_API_KEY environment variable is not set or is empty. Set GEMINI_API_KEY in the environment (it is never read from appsettings.json) and run ConCal again.";

    [Fact]
    public void Type_IsSealed_AndDerivesFromInvalidOperationException()
    {
        typeof(MissingGeminiApiKeyException).IsSealed.Should().BeTrue();
        typeof(MissingGeminiApiKeyException).BaseType.Should().Be(typeof(InvalidOperationException));
        typeof(MissingGeminiApiKeyException).IsPublic.Should().BeTrue();
    }

    [Fact]
    public void ParameterlessConstructor_UsesExactActionableMessage()
    {
        var exception = new MissingGeminiApiKeyException();

        exception.Message.Should().Be(ExpectedMessage);
    }

    [Fact]
    public void ParameterlessConstructor_HasNoInnerExceptionAndNoData()
    {
        var exception = new MissingGeminiApiKeyException();

        exception.InnerException.Should().BeNull();
        exception.Data.Count.Should().Be(0);
    }

    [Fact]
    public void Message_IsConstantAcrossInstances()
    {
        new MissingGeminiApiKeyException().Message
            .Should().Be(new MissingGeminiApiKeyException().Message);
    }

    [Fact]
    public void ToString_ContainsMessage_AndTypeName()
    {
        var text = new MissingGeminiApiKeyException().ToString();

        text.Should().Contain(ExpectedMessage);
        text.Should().Contain(nameof(MissingGeminiApiKeyException));
    }

    [Fact]
    public void Type_DeclaresNoPropertiesBeyondThoseInheritedFromException()
    {
        var declared = typeof(MissingGeminiApiKeyException).GetProperties(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);

        // Overrides of inherited Exception members are tolerated; any new member is not.
        var inheritedNames = typeof(InvalidOperationException)
            .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

        declared.Where(p => !inheritedNames.Contains(p.Name))
            .Should().BeEmpty("the exception must not expose any extra property that could carry the key value");
    }

    [Fact]
    public void Type_DeclaresNoStringPropertyOtherThanInheritedExceptionOnes()
    {
        var exceptionStringProperties = typeof(Exception)
            .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string))
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

        typeof(MissingGeminiApiKeyException)
            .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(p => p.PropertyType == typeof(string) && !exceptionStringProperties.Contains(p.Name))
            .Should().BeEmpty();
    }

    [Fact]
    public void Type_DeclaresNoInstanceFieldThatCouldCarryAValue()
    {
        typeof(MissingGeminiApiKeyException)
            .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Should().BeEmpty();
    }

    [Fact]
    public void Type_ExposesNoPublicConstructorAcceptingAString()
    {
        // A string-accepting public ctor would invite callers to put the key value into the message.
        typeof(MissingGeminiApiKeyException)
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .SelectMany(c => c.GetParameters())
            .Should().NotContain(p => p.ParameterType == typeof(string));
    }
}
