using ConCal.Configuration;
using ConCal.Pipeline.Startup;
using ConCal.Tests.Configuration;

namespace ConCal.Tests.Pipeline.Startup;

/// <summary>Runtime safety bounds layered on top of the Phase 1 validator.</summary>
public sealed class ConCalRuntimeOptionsValidatorTests
{
    private const string ModelError = "Llm:Model may only contain ASCII letters, digits, '.', '_' and '-'.";
    private const string ModelLengthError = "Llm:Model must be at most 128 characters long.";
    private const string TimeoutError = "Llm:RequestTimeoutSeconds must be less than or equal to 600.";
    private const string RetriesError = "Llm:Retry:MaxRetries must be less than or equal to 10.";
    private const string BackoffError = "Llm:Retry:MaxBackoffMs must be less than or equal to 300000.";

    private readonly ConCalRuntimeOptionsValidator _validator = new();

    private static ConCalOptions WithModel(string model)
    {
        var options = ValidOptions.Create();
        options.Llm.Model = model;
        return options;
    }

    [Fact]
    public void DefaultOptions_Succeed()
        => _validator.Validate(null, ValidOptions.Create()).Succeeded.Should().BeTrue();

    [Fact]
    public void NullOptions_Skip()
        => _validator.Validate(null, null!).Skipped.Should().BeTrue();

    [Fact]
    public void NullLlmSection_IsLeftToPhase1()
    {
        var options = ValidOptions.Create();
        options.Llm = null!;

        _validator.Validate(null, options).Skipped.Should().BeTrue();
    }

    [Fact]
    public void NullRetrySection_IsLeftToPhase1_ButOtherLlmRulesStillApply()
    {
        var options = ValidOptions.Create();
        options.Llm.Retry = null!;
        options.Llm.RequestTimeoutSeconds = 601;

        _validator.Validate(null, options).Failures.Should().Equal(TimeoutError);
    }

    [Theory]
    [InlineData("gemini-3.5-flash-lite")]
    [InlineData("Model_V2")]
    [InlineData("abcXYZ0189._-")]
    public void LegalModelNames_Succeed(string model)
        => _validator.Validate(null, WithModel(model)).Succeeded.Should().BeTrue();

    [Theory]
    [InlineData("models/gemini")]
    [InlineData("gemini?x")]
    [InlineData("gemini flash")]
    [InlineData("gemini%20")]
    [InlineData("modèle")]
    [InlineData("geminié")]
    public void IllegalModelNames_Fail(string model)
        => _validator.Validate(null, WithModel(model)).Failures.Should().Equal(ModelError);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void BlankModel_IsLeftToPhase1(string? model)
        => _validator.Validate(null, WithModel(model!)).Succeeded.Should().BeTrue();

    [Theory]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void ModelLength_Bound(int length, bool valid)
    {
        ConCalRuntimeOptionsValidator.MaxModelLength.Should().Be(128);

        AssertBound(WithModel(new string('m', length)), valid, ModelLengthError);
    }

    [Fact]
    public void OverlongIllegalModel_ReportsBothProblems()
        => _validator.Validate(null, WithModel(new string('m', 128) + "/")).Failures.Should()
            .Equal(ModelLengthError, ModelError);

    [Fact]
    public void OverlongBlankModel_IsLeftToPhase1()
        => _validator.Validate(null, WithModel(new string(' ', 200))).Succeeded.Should().BeTrue();

    [Theory]
    [InlineData(600, true)]
    [InlineData(601, false)]
    public void RequestTimeoutSeconds_Bound(int value, bool valid)
    {
        var options = ValidOptions.Create();
        options.Llm.RequestTimeoutSeconds = value;

        AssertBound(options, valid, TimeoutError);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void MaxRetries_Bound(int value, bool valid)
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.MaxRetries = value;

        AssertBound(options, valid, RetriesError);
    }

    [Theory]
    [InlineData(300000, true)]
    [InlineData(300001, false)]
    public void MaxBackoffMs_Bound(int value, bool valid)
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.MaxBackoffMs = value;

        AssertBound(options, valid, BackoffError);
    }

    [Fact]
    public void AllViolations_AreReportedTogether()
    {
        var options = WithModel("bad/model");
        options.Llm.RequestTimeoutSeconds = 601;
        options.Llm.Retry.MaxRetries = 11;
        options.Llm.Retry.MaxBackoffMs = 300001;

        _validator.Validate(null, options).Failures.Should()
            .Equal(ModelError, TimeoutError, RetriesError, BackoffError);
    }

    private void AssertBound(ConCalOptions options, bool valid, string error)
    {
        var result = _validator.Validate(null, options);
        if (valid)
        {
            result.Succeeded.Should().BeTrue();
        }
        else
        {
            result.Failures.Should().Equal(error);
        }
    }
}
