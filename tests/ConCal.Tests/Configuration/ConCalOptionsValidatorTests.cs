using ConCal.Configuration;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Configuration;

/// <summary>Epic #94 FR-3 / AC-5 and Issue #100 validation rules: collect-all validation with exact colon-path messages.</summary>
public class ConCalOptionsValidatorTests
{
    private static ValidateOptionsResult Validate(ConCalOptions? options, StringComparison comparison = StringComparison.Ordinal)
        => new ConCalOptionsValidator(comparison).Validate(Options.DefaultName, options!);

    private static void ShouldFailWithExactly(ValidateOptionsResult result, params string[] expected)
    {
        result.Succeeded.Should().BeFalse();
        result.Failed.Should().BeTrue();
        result.Failures.Should().NotBeNull();
        result.Failures!.Should().BeEquivalentTo(expected);
    }

    private static void ShouldSucceed(ValidateOptionsResult result)
    {
        result.Succeeded.Should().BeTrue(result.FailureMessage);
        result.Failed.Should().BeFalse();
    }

    // ---------------------------------------------------------------- baseline

    [Fact]
    public void Implements_IValidateOptions()
    {
        new ConCalOptionsValidator().Should().BeAssignableTo<IValidateOptions<ConCalOptions>>();
    }

    [Theory]
    [InlineData(StringComparison.Ordinal)]
    [InlineData(StringComparison.OrdinalIgnoreCase)]
    public void ValidOptions_Succeeds(StringComparison comparison)
    {
        ShouldSucceed(Validate(ValidOptions.Create(), comparison));
    }

    [Fact]
    public void ValidOptions_ReturnsSuccessSingleton()
    {
        Validate(ValidOptions.Create()).Should().BeSameAs(ValidateOptionsResult.Success);
    }

    [Fact]
    public void ValidOptions_SucceedsForNamedInstanceToo()
    {
        new ConCalOptionsValidator(StringComparison.Ordinal).Validate("named", ValidOptions.Create())
            .Succeeded.Should().BeTrue();
    }

    // ---------------------------------------------------------------- null root / sections

    [Fact]
    public void NullRoot_FailsWithSingleMessage()
    {
        ShouldFailWithExactly(Validate(null), "ConCalOptions must not be null.");
    }

    [Fact]
    public void NullDatabase_Fails()
    {
        var options = ValidOptions.Create();
        options.Database = null!;

        ShouldFailWithExactly(Validate(options), "Database section must not be null.");
    }

    [Fact]
    public void NullCollections_Fails()
    {
        var options = ValidOptions.Create();
        options.Collections = null!;

        ShouldFailWithExactly(Validate(options), "Collections section must not be null.");
    }

    [Fact]
    public void NullFiltering_Fails()
    {
        var options = ValidOptions.Create();
        options.Filtering = null!;

        ShouldFailWithExactly(Validate(options), "Filtering section must not be null.");
    }

    [Fact]
    public void NullLlm_FailsWithoutReportingRetry()
    {
        var options = ValidOptions.Create();
        options.Llm = null!;

        ShouldFailWithExactly(Validate(options), "Llm section must not be null.");
    }

    [Fact]
    public void NullLlmRetry_Fails()
    {
        var options = ValidOptions.Create();
        options.Llm.Retry = null!;

        ShouldFailWithExactly(Validate(options), "Llm:Retry section must not be null.");
    }

    [Fact]
    public void NullLlmRetry_StillValidatesOtherLlmFields()
    {
        var options = ValidOptions.Create();
        options.Llm.Retry = null!;
        options.Llm.Model = " ";

        ShouldFailWithExactly(
            Validate(options),
            "Llm:Retry section must not be null.",
            "Llm:Model must not be empty or whitespace.");
    }

    [Fact]
    public void NullNormalization_Fails()
    {
        var options = ValidOptions.Create();
        options.Normalization = null!;

        ShouldFailWithExactly(Validate(options), "Normalization section must not be null.");
    }

    [Fact]
    public void NullLogging_Fails()
    {
        var options = ValidOptions.Create();
        options.Logging = null!;

        ShouldFailWithExactly(Validate(options), "Logging section must not be null.");
    }

    [Fact]
    public void AllSectionsNull_ReportsEverySectionTogether()
    {
        var options = new ConCalOptions
        {
            Database = null!,
            Collections = null!,
            Filtering = null!,
            Llm = null!,
            Normalization = null!,
            Logging = null!,
        };

        ShouldFailWithExactly(
            Validate(options),
            "Database section must not be null.",
            "Collections section must not be null.",
            "Filtering section must not be null.",
            "Llm section must not be null.",
            "Normalization section must not be null.",
            "Logging section must not be null.");
    }

    // ---------------------------------------------------------------- database paths

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void BlankClementineDbPath_Fails(string? value)
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = value!;

        ShouldFailWithExactly(Validate(options), "Database:ClementineDbPath must not be empty or whitespace.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void BlankOutputDbPath_Fails(string? value)
    {
        var options = ValidOptions.Create();
        options.Database.OutputDbPath = value!;

        ShouldFailWithExactly(Validate(options), "Database:OutputDbPath must not be empty or whitespace.");
    }

    [Fact]
    public void BothDbPathsBlank_ReportsBothAndSkipsEqualityCheck()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "";
        options.Database.OutputDbPath = "";

        ShouldFailWithExactly(
            Validate(options),
            "Database:ClementineDbPath must not be empty or whitespace.",
            "Database:OutputDbPath must not be empty or whitespace.");
    }

    [Theory]
    [InlineData(StringComparison.Ordinal)]
    [InlineData(StringComparison.OrdinalIgnoreCase)]
    public void IdenticalDbPaths_Fail(StringComparison comparison)
    {
        var options = ValidOptions.Create();
        options.Database.OutputDbPath = ValidOptions.ClementinePath;

        ShouldFailWithExactly(
            Validate(options, comparison),
            "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
    }

    [Fact]
    public void RelativeAndAbsoluteEquivalentDbPaths_Fail()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "music_connections.db";
        options.Database.OutputDbPath = Path.GetFullPath("music_connections.db");

        ShouldFailWithExactly(
            Validate(options),
            "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
    }

    [Fact]
    public void DotSlashRelativeAndPlainRelativeDbPaths_Fail()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "./music_connections.db";
        options.Database.OutputDbPath = "music_connections.db";

        ShouldFailWithExactly(
            Validate(options),
            "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
    }

    [Fact]
    public void DbPathsDifferingOnlyBySurroundingWhitespace_Fail()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "  " + ValidOptions.ClementinePath + "  ";
        options.Database.OutputDbPath = ValidOptions.ClementinePath;

        ShouldFailWithExactly(
            Validate(options),
            "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
    }

    [Fact]
    public void CaseOnlyDifferentDbPaths_FailUnderOrdinalIgnoreCase()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "/data/Clementine.db";
        options.Database.OutputDbPath = "/data/clementine.db";

        ShouldFailWithExactly(
            Validate(options, StringComparison.OrdinalIgnoreCase),
            "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
    }

    [Fact]
    public void CaseOnlyDifferentDbPaths_SucceedUnderOrdinal()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "/data/Clementine.db";
        options.Database.OutputDbPath = "/data/clementine.db";

        ShouldSucceed(Validate(options, StringComparison.Ordinal));
    }

    [Fact]
    public void PublicCtor_UsesCurrentOperatingSystemPathComparison()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "/data/Clementine.db";
        options.Database.OutputDbPath = "/data/clementine.db";

        var result = new ConCalOptionsValidator().Validate(Options.DefaultName, options);

        if (OperatingSystem.IsWindows())
        {
            ShouldFailWithExactly(
                result,
                "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
        }
        else
        {
            ShouldSucceed(result);
        }
    }

    [Fact]
    public void InvalidClementineDbPath_FailsAndSkipsEqualityCheck()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "/data/bad\0name.db";

        ShouldFailWithExactly(Validate(options), "Database:ClementineDbPath is not a valid file path.");
    }

    [Fact]
    public void InvalidOutputDbPath_FailsAndSkipsEqualityCheck()
    {
        var options = ValidOptions.Create();
        options.Database.OutputDbPath = "/data/bad\0name.db";

        ShouldFailWithExactly(Validate(options), "Database:OutputDbPath is not a valid file path.");
    }

    [Fact]
    public void BothDbPathsInvalidAndIdentical_ReportsBothInvalidButNoEquality()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "\0";
        options.Database.OutputDbPath = "\0";

        ShouldFailWithExactly(
            Validate(options),
            "Database:ClementineDbPath is not a valid file path.",
            "Database:OutputDbPath is not a valid file path.");
    }

    [Fact]
    public void BlankClementineAndInvalidOutputDbPath_ReportsBoth()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = " ";
        options.Database.OutputDbPath = "x\0y";

        ShouldFailWithExactly(
            Validate(options),
            "Database:ClementineDbPath must not be empty or whitespace.",
            "Database:OutputDbPath is not a valid file path.");
    }

    // ---------------------------------------------------------------- lists

    [Fact]
    public void NullPathMatchTokens_Fails()
    {
        var options = ValidOptions.Create();
        options.Collections.PathMatchTokens = null!;

        ShouldFailWithExactly(Validate(options), "Collections:PathMatchTokens must not be null.");
    }

    [Fact]
    public void NullVariousArtistsIgnoreList_Fails()
    {
        var options = ValidOptions.Create();
        options.Filtering.VariousArtistsIgnoreList = null!;

        ShouldFailWithExactly(Validate(options), "Filtering:VariousArtistsIgnoreList must not be null.");
    }

    [Fact]
    public void EmptyPathMatchTokens_IsValid()
    {
        var options = ValidOptions.Create();
        options.Collections.PathMatchTokens = [];

        ShouldSucceed(Validate(options));
    }

    [Fact]
    public void EmptyVariousArtistsIgnoreList_IsValid()
    {
        var options = ValidOptions.Create();
        options.Filtering.VariousArtistsIgnoreList = [];

        ShouldSucceed(Validate(options));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankPathMatchToken_FailsNamingIndex(string? blank)
    {
        var options = ValidOptions.Create();
        options.Collections.PathMatchTokens = ["SXSW", blank!];

        ShouldFailWithExactly(Validate(options), "Collections:PathMatchTokens[1] must not be empty or whitespace.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankVariousArtistsIgnoreEntry_FailsNamingIndex(string? blank)
    {
        var options = ValidOptions.Create();
        options.Filtering.VariousArtistsIgnoreList = [blank!, "VA"];

        ShouldFailWithExactly(Validate(options), "Filtering:VariousArtistsIgnoreList[0] must not be empty or whitespace.");
    }

    [Fact]
    public void MultipleBlankListEntries_ReportEachIndex()
    {
        var options = ValidOptions.Create();
        options.Collections.PathMatchTokens = ["", "SXSW", " "];
        options.Filtering.VariousArtistsIgnoreList = ["VA", "\t"];

        ShouldFailWithExactly(
            Validate(options),
            "Collections:PathMatchTokens[0] must not be empty or whitespace.",
            "Collections:PathMatchTokens[2] must not be empty or whitespace.",
            "Filtering:VariousArtistsIgnoreList[1] must not be empty or whitespace.");
    }

    [Fact]
    public void InvalidPathMatchTokens_DoNotAffectVariousArtistsIgnoreList()
    {
        var options = ValidOptions.Create();
        options.Collections.PathMatchTokens = null!;

        var result = Validate(options);

        result.Failures.Should().NotContain(f => f.StartsWith("Filtering:", StringComparison.Ordinal));
    }

    [Fact]
    public void InvalidVariousArtistsIgnoreList_DoesNotAffectPathMatchTokens()
    {
        var options = ValidOptions.Create();
        options.Filtering.VariousArtistsIgnoreList = null!;

        var result = Validate(options);

        result.Failures.Should().NotContain(f => f.StartsWith("Collections:", StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------- llm

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void BlankModel_Fails(string? model)
    {
        var options = ValidOptions.Create();
        options.Llm.Model = model!;

        ShouldFailWithExactly(Validate(options), "Llm:Model must not be empty or whitespace.");
    }

    public static TheoryData<string, Action<LlmOptions, int>, int> LlmPositiveIntCases()
    {
        var data = new TheoryData<string, Action<LlmOptions, int>, int>();
        foreach (var value in new[] { 0, -1, int.MinValue })
        {
            data.Add("CreditBatchSize", (o, v) => o.CreditBatchSize = v, value);
            data.Add("AlbumBatchSize", (o, v) => o.AlbumBatchSize = v, value);
            data.Add("TrackBatchSize", (o, v) => o.TrackBatchSize = v, value);
            data.Add("MaxConcurrency", (o, v) => o.MaxConcurrency = v, value);
            data.Add("RequestTimeoutSeconds", (o, v) => o.RequestTimeoutSeconds = v, value);
            data.Add("MaxConsecutiveBatchFailures", (o, v) => o.MaxConsecutiveBatchFailures = v, value);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LlmPositiveIntCases))]
    public void NonPositiveLlmInt_Fails(string key, Action<LlmOptions, int> set, int value)
    {
        var options = ValidOptions.Create();
        set(options.Llm, value);

        ShouldFailWithExactly(Validate(options), $"Llm:{key} must be greater than or equal to 1.");
    }

    public static TheoryData<Action<LlmOptions>> LlmLowerBoundaryCases() => new()
    {
        o => o.CreditBatchSize = 1,
        o => o.AlbumBatchSize = 1,
        o => o.TrackBatchSize = 1,
        o => o.MaxConcurrency = 1,
        o => o.RequestTimeoutSeconds = 1,
        o => o.MaxConsecutiveBatchFailures = 1,
        o => o.MinDelayBetweenRequestsMs = 0,
    };

    [Theory]
    [MemberData(nameof(LlmLowerBoundaryCases))]
    public void LlmIntAtLowerBoundary_IsValid(Action<LlmOptions> set)
    {
        var options = ValidOptions.Create();
        set(options.Llm);

        ShouldSucceed(Validate(options));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NegativeMinDelayBetweenRequestsMs_Fails(int value)
    {
        var options = ValidOptions.Create();
        options.Llm.MinDelayBetweenRequestsMs = value;

        ShouldFailWithExactly(Validate(options), "Llm:MinDelayBetweenRequestsMs must be greater than or equal to 0.");
    }

    // ---------------------------------------------------------------- llm retry

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void NegativeMaxRetries_Fails(int value)
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.MaxRetries = value;

        ShouldFailWithExactly(Validate(options), "Llm:Retry:MaxRetries must be greater than or equal to 0.");
    }

    [Fact]
    public void ZeroMaxRetries_IsValid()
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.MaxRetries = 0;

        ShouldSucceed(Validate(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InitialBackoffBelowOne_Fails(int value)
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.InitialBackoffMs = value;

        ShouldFailWithExactly(Validate(options), "Llm:Retry:InitialBackoffMs must be greater than or equal to 1.");
    }

    [Fact]
    public void MaxBackoffBelowInitialBackoff_Fails()
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.InitialBackoffMs = 1000;
        options.Llm.Retry.MaxBackoffMs = 999;

        ShouldFailWithExactly(
            Validate(options),
            "Llm:Retry:MaxBackoffMs must be greater than or equal to Llm:Retry:InitialBackoffMs.");
    }

    [Fact]
    public void MaxBackoffEqualToInitialBackoff_IsValid()
    {
        var options = ValidOptions.Create();
        options.Llm.Retry.InitialBackoffMs = 1;
        options.Llm.Retry.MaxBackoffMs = 1;

        ShouldSucceed(Validate(options));
    }

    // ---------------------------------------------------------------- logging

    [Theory]
    [InlineData("Trace")]
    [InlineData("Debug")]
    [InlineData("Information")]
    [InlineData("Warning")]
    [InlineData("Error")]
    [InlineData("Critical")]
    [InlineData("None")]
    [InlineData("warning")]
    [InlineData("INFORMATION")]
    [InlineData("tRaCe")]
    public void AllowedMinimumLevel_IsAcceptedCaseInsensitively(string level)
    {
        var options = ValidOptions.Create();
        options.Logging.MinimumLevel = level;

        ShouldSucceed(Validate(options));
    }

    [Theory]
    [InlineData("Verbose")]
    [InlineData("1")]
    [InlineData("999")]
    [InlineData("-1")]
    [InlineData("Info")]
    [InlineData("Warning,Error")]
    public void UnknownOrNumericMinimumLevel_Fails(string level)
    {
        var options = ValidOptions.Create();
        options.Logging.MinimumLevel = level;

        ShouldFailWithExactly(
            Validate(options),
            "Logging:MinimumLevel must be one of: Trace, Debug, Information, Warning, Error, Critical, None.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankMinimumLevel_Fails(string? level)
    {
        var options = ValidOptions.Create();
        options.Logging.MinimumLevel = level!;

        ShouldFailWithExactly(Validate(options), "Logging:MinimumLevel must not be empty or whitespace.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveProgressReportEveryNBatches_Fails(int value)
    {
        var options = ValidOptions.Create();
        options.Logging.ProgressReportEveryNBatches = value;

        ShouldFailWithExactly(Validate(options), "Logging:ProgressReportEveryNBatches must be greater than or equal to 1.");
    }

    // ---------------------------------------------------------------- collect-all

    [Fact]
    public void MultipleInvalidFields_AreAllReportedTogether()
    {
        var options = ValidOptions.Create();
        options.Database.ClementineDbPath = "";
        options.Database.OutputDbPath = "bad\0path.db";
        options.Collections = null!;
        options.Filtering.VariousArtistsIgnoreList = ["VA", " "];
        options.Llm.Model = "";
        options.Llm.CreditBatchSize = 0;
        options.Llm.AlbumBatchSize = 0;
        options.Llm.TrackBatchSize = 0;
        options.Llm.MaxConcurrency = 0;
        options.Llm.RequestTimeoutSeconds = 0;
        options.Llm.MinDelayBetweenRequestsMs = -1;
        options.Llm.MaxConsecutiveBatchFailures = 0;
        options.Llm.Retry.MaxRetries = -1;
        options.Llm.Retry.InitialBackoffMs = 1000;
        options.Llm.Retry.MaxBackoffMs = 500;
        options.Normalization = null!;
        options.Logging.MinimumLevel = "Verbose";
        options.Logging.ProgressReportEveryNBatches = 0;

        var result = Validate(options);

        string[] expected =
        [
            "Database:ClementineDbPath must not be empty or whitespace.",
            "Database:OutputDbPath is not a valid file path.",
            "Collections section must not be null.",
            "Filtering:VariousArtistsIgnoreList[1] must not be empty or whitespace.",
            "Llm:Model must not be empty or whitespace.",
            "Llm:CreditBatchSize must be greater than or equal to 1.",
            "Llm:AlbumBatchSize must be greater than or equal to 1.",
            "Llm:TrackBatchSize must be greater than or equal to 1.",
            "Llm:MaxConcurrency must be greater than or equal to 1.",
            "Llm:RequestTimeoutSeconds must be greater than or equal to 1.",
            "Llm:MinDelayBetweenRequestsMs must be greater than or equal to 0.",
            "Llm:MaxConsecutiveBatchFailures must be greater than or equal to 1.",
            "Llm:Retry:MaxRetries must be greater than or equal to 0.",
            "Llm:Retry:MaxBackoffMs must be greater than or equal to Llm:Retry:InitialBackoffMs.",
            "Normalization section must not be null.",
            "Logging:MinimumLevel must be one of: Trace, Debug, Information, Warning, Error, Critical, None.",
            "Logging:ProgressReportEveryNBatches must be greater than or equal to 1.",
        ];

        ShouldFailWithExactly(result, expected);
        result.Failures.Should().HaveCount(17);
        result.FailureMessage.Should().Contain("Database:ClementineDbPath").And.Contain("Logging:ProgressReportEveryNBatches");
    }

    [Fact]
    public void InitialBackoffZeroAndBlankLoggingAndDuplicatePaths_AreAllReportedTogether()
    {
        var options = ValidOptions.Create();
        options.Database.OutputDbPath = ValidOptions.ClementinePath;
        options.Collections.PathMatchTokens = null!;
        options.Filtering = null!;
        options.Llm.Retry.InitialBackoffMs = 0;
        options.Llm.Retry.MaxBackoffMs = 60000;
        options.Logging.MinimumLevel = " ";

        ShouldFailWithExactly(
            Validate(options),
            "Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.",
            "Collections:PathMatchTokens must not be null.",
            "Filtering section must not be null.",
            "Llm:Retry:InitialBackoffMs must be greater than or equal to 1.",
            "Logging:MinimumLevel must not be empty or whitespace.");
    }
}
