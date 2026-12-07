using ConCal.Abstractions;

namespace ConCal.Tests.Abstractions;

public sealed class LlmBatchExceptionTests
{
    [Fact]
    public void LlmBatchException_IsPublicSealedAndDerivesFromException()
    {
        var type = typeof(LlmBatchException);

        type.IsPublic.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
        type.Namespace.Should().Be("ConCal.Abstractions");
        type.BaseType.Should().Be(typeof(Exception));
    }

    [Fact]
    public void LlmBatchException_HasExactlyTheFrozenPublicConstructor()
    {
        var constructors = typeof(LlmBatchException).GetConstructors();

        constructors.Should().ContainSingle();
        var parameters = constructors[0].GetParameters();
        parameters.Select(p => (p.ParameterType, p.Name!)).Should().Equal(
            (typeof(string), "message"),
            (typeof(bool), "isTransient"),
            (typeof(int), "retryCount"),
            (typeof(int?), "httpStatusCode"),
            (typeof(Exception), "innerException"),
            (typeof(string), "providerStatus"),
            (typeof(string), "providerMessage"));
        parameters[0].HasDefaultValue.Should().BeFalse();
        parameters[1].HasDefaultValue.Should().BeFalse();
        parameters[2].HasDefaultValue.Should().BeFalse();
        parameters[3].HasDefaultValue.Should().BeTrue();
        parameters[3].DefaultValue.Should().BeNull();
        parameters[4].HasDefaultValue.Should().BeTrue();
        parameters[4].DefaultValue.Should().BeNull();
        parameters[5].HasDefaultValue.Should().BeTrue();
        parameters[5].DefaultValue.Should().BeNull();
        parameters[6].HasDefaultValue.Should().BeTrue();
        parameters[6].DefaultValue.Should().BeNull();
    }

    [Theory]
    [InlineData(nameof(LlmBatchException.IsTransient), typeof(bool))]
    [InlineData(nameof(LlmBatchException.RetryCount), typeof(int))]
    [InlineData(nameof(LlmBatchException.HttpStatusCode), typeof(int?))]
    [InlineData(nameof(LlmBatchException.ProviderStatus), typeof(string))]
    [InlineData(nameof(LlmBatchException.ProviderMessage), typeof(string))]
    public void LlmBatchException_ContractProperties_AreReadOnly(string name, Type expectedType)
    {
        var property = typeof(LlmBatchException).GetProperty(name);

        property.Should().NotBeNull();
        property!.PropertyType.Should().Be(expectedType);
        property.CanRead.Should().BeTrue();
        property.SetMethod.Should().BeNull($"{name} must have no setter (not even init)");
    }

    [Fact]
    public void Constructor_AllArguments_RoundTripsEveryProperty()
    {
        var inner = new HttpRequestException("socket closed");

        var exception = new LlmBatchException("batch failed", isTransient: true, retryCount: 4, httpStatusCode: 503, innerException: inner);

        exception.Message.Should().Be("batch failed");
        exception.IsTransient.Should().BeTrue();
        exception.RetryCount.Should().Be(4);
        exception.HttpStatusCode.Should().Be(503);
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void Constructor_RequiredArgumentsOnly_DefaultsStatusCodeAndInnerExceptionToNull()
    {
        var exception = new LlmBatchException("malformed JSON", isTransient: false, retryCount: 0);

        exception.Message.Should().Be("malformed JSON");
        exception.IsTransient.Should().BeFalse();
        exception.RetryCount.Should().Be(0);
        exception.HttpStatusCode.Should().BeNull();
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_StatusCodeWithoutInnerException_KeepsInnerExceptionNull()
    {
        var exception = new LlmBatchException("bad request", isTransient: false, retryCount: 1, httpStatusCode: 400);

        exception.HttpStatusCode.Should().Be(400);
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_InnerExceptionWithoutStatusCode_PreservesInnerAndLeavesStatusNull()
    {
        var inner = new TaskCanceledException("timeout");

        var exception = new LlmBatchException("timed out", isTransient: true, retryCount: 5, innerException: inner);

        exception.HttpStatusCode.Should().BeNull();
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void LlmBatchException_CanBeThrownAndCaughtAsException()
    {
        Action act = () => throw new LlmBatchException("boom", isTransient: false, retryCount: 2, httpStatusCode: 500);

        act.Should().ThrowExactly<LlmBatchException>()
            .Which.Should().BeAssignableTo<Exception>()
            .And.Match<LlmBatchException>(e => e.RetryCount == 2 && e.HttpStatusCode == 500 && e.Message == "boom");
    }

    [Fact]
    public void Constructor_ProviderDetail_RoundTrips_AndDefaultsToNull()
    {
        var withDetail = new LlmBatchException(
            "denied", isTransient: false, retryCount: 0, httpStatusCode: 403,
            providerStatus: "PERMISSION_DENIED", providerMessage: "Key leaked.");
        var legacy = new LlmBatchException("denied", false, 0, 403);

        withDetail.ProviderStatus.Should().Be("PERMISSION_DENIED");
        withDetail.ProviderMessage.Should().Be("Key leaked.");
        legacy.ProviderStatus.Should().BeNull();
        legacy.ProviderMessage.Should().BeNull();
    }
}
