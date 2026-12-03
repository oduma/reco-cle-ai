using System.Reflection;
using ConCal.Configuration;

namespace ConCal.Tests.Configuration;

/// <summary>Epic #94 FR-3: every options class exposes the exact Section 5.2 property names and C# defaults.</summary>
public class ConCalOptionsDefaultsTests
{
    [Fact]
    public void SectionNames_AreExact()
    {
        DatabaseOptions.SectionName.Should().Be("Database");
        CollectionsOptions.SectionName.Should().Be("Collections");
        FilteringOptions.SectionName.Should().Be("Filtering");
        LlmOptions.SectionName.Should().Be("Llm");
        LlmRetryOptions.SectionName.Should().Be("Retry");
        NormalizationOptions.SectionName.Should().Be("Normalization");
        LoggingOptions.SectionName.Should().Be("Logging");
    }

    [Fact]
    public void Root_InitializesEveryNestedSection()
    {
        var options = new ConCalOptions();

        options.Database.Should().NotBeNull();
        options.Collections.Should().NotBeNull();
        options.Filtering.Should().NotBeNull();
        options.Llm.Should().NotBeNull();
        options.Llm.Retry.Should().NotBeNull();
        options.Normalization.Should().NotBeNull();
        options.Logging.Should().NotBeNull();
    }

    [Fact]
    public void Database_Defaults()
    {
        var database = new ConCalOptions().Database;

        database.ClementineDbPath.Should().Be(string.Empty);
        database.OutputDbPath.Should().Be("./music_connections.db");
    }

    [Fact]
    public void Collections_Defaults()
    {
        var collections = new ConCalOptions().Collections;

        collections.PathMatchTokens.Should().Equal("Pop-Compilations", "SXSW", "Late Night Tales");
        collections.CaseSensitive.Should().BeFalse();
    }

    [Fact]
    public void Filtering_Defaults()
    {
        new ConCalOptions().Filtering.VariousArtistsIgnoreList.Should().Equal(
            "VA", "V.A.", "Various", "Various Artists", "Various Artist", "Compilation");
    }

    [Fact]
    public void Llm_Defaults()
    {
        var llm = new ConCalOptions().Llm;

        llm.Model.Should().Be("gemini-3.5-flash-lite");
        llm.CreditBatchSize.Should().Be(100);
        llm.AlbumBatchSize.Should().Be(100);
        llm.TrackBatchSize.Should().Be(50);
        llm.MaxConcurrency.Should().Be(2);
        llm.RequestTimeoutSeconds.Should().Be(60);
        llm.MinDelayBetweenRequestsMs.Should().Be(250);
        llm.MaxConsecutiveBatchFailures.Should().Be(5);
    }

    [Fact]
    public void LlmRetry_Defaults()
    {
        var retry = new ConCalOptions().Llm.Retry;

        retry.MaxRetries.Should().Be(5);
        retry.InitialBackoffMs.Should().Be(1000);
        retry.MaxBackoffMs.Should().Be(60000);
        retry.UseJitter.Should().BeTrue();
    }

    [Fact]
    public void Normalization_Defaults()
    {
        var normalization = new ConCalOptions().Normalization;

        normalization.RunPass2OnCompletion.Should().BeTrue();
        normalization.StripLeadingTheForMatching.Should().BeFalse();
    }

    [Fact]
    public void Logging_Defaults()
    {
        var logging = new ConCalOptions().Logging;

        logging.MinimumLevel.Should().Be("Information");
        logging.ProgressReportEveryNBatches.Should().Be(1);
    }

    [Fact]
    public void Defaults_ListsAreIndependentPerInstance()
    {
        var first = new ConCalOptions();
        var second = new ConCalOptions();

        first.Collections.PathMatchTokens.Add("Extra");
        first.Filtering.VariousArtistsIgnoreList.Clear();

        second.Collections.PathMatchTokens.Should().HaveCount(3);
        second.Filtering.VariousArtistsIgnoreList.Should().HaveCount(6);
    }

    [Fact]
    public void Defaults_PassValidation_OnceClementinePathIsSupplied()
    {
        var options = new ConCalOptions();
        options.Database.ClementineDbPath = "/path/to/clementine.db";

        new ConCalOptionsValidator(StringComparison.Ordinal)
            .Validate(Microsoft.Extensions.Options.Options.DefaultName, options)
            .Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Defaults_FailValidation_BecauseClementinePathIsEmpty()
    {
        var result = new ConCalOptionsValidator(StringComparison.Ordinal)
            .Validate(Microsoft.Extensions.Options.Options.DefaultName, new ConCalOptions());

        result.Failures.Should().BeEquivalentTo("Database:ClementineDbPath must not be empty or whitespace.");
    }

    [Fact]
    public void LlmOptions_HasNoApiKeyProperty()
    {
        typeof(LlmOptions).GetProperty("ApiKey", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.IgnoreCase)
            .Should().BeNull();
    }

    [Fact]
    public void NoOptionsType_DeclaresAnyApiKeyMember()
    {
        Type[] optionTypes =
        [
            typeof(ConCalOptions), typeof(DatabaseOptions), typeof(CollectionsOptions), typeof(FilteringOptions),
            typeof(LlmOptions), typeof(LlmRetryOptions), typeof(NormalizationOptions), typeof(LoggingOptions),
        ];

        optionTypes
            .SelectMany(t => t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            .Where(m => m.Name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase))
            .Should().BeEmpty();
    }

    [Fact]
    public void SectionSetters_ArePublic_SoBinderAndTestsCanAssignNull()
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
        var llm = new LlmOptions { Retry = null! };

        options.Database.Should().BeNull();
        options.Collections.Should().BeNull();
        options.Filtering.Should().BeNull();
        options.Llm.Should().BeNull();
        options.Normalization.Should().BeNull();
        options.Logging.Should().BeNull();
        llm.Retry.Should().BeNull();
    }
}
