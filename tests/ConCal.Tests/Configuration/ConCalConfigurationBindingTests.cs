using System.Text;
using ConCal.Configuration;
using ConCal.Tests.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Configuration;

/// <summary>
/// Epic #94 AC-4 and Issue #100 D8: <c>AddConCalConfiguration</c> binds the committed appsettings.json,
/// validates on start, and binds both list settings with replace-not-append semantics, independently.
/// </summary>
public class ConCalConfigurationBindingTests
{
    private const string ValidDatabaseJson =
        "\"Database\": { \"ClementineDbPath\": \"/data/clementine.db\", \"OutputDbPath\": \"/data/out.db\" }";

    private static readonly string[] DefaultTokens = ["Pop-Compilations", "SXSW", "Late Night Tales"];

    private static readonly string[] DefaultIgnoreList =
        ["VA", "V.A.", "Various", "Various Artists", "Various Artist", "Compilation"];

    private static string CommittedAppSettingsPath => Path.Combine(RepositoryRoot.ConCalSourceDir, "appsettings.json");

    private static IConfiguration FromJson(string json)
        => new ConfigurationBuilder()
            .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(json)))
            .Build();

    /// <summary>Builds a JSON document that always has a valid Database section plus the given extra sections.</summary>
    private static IConfiguration FromSections(string extraSections)
        => FromJson("{ " + ValidDatabaseJson + (extraSections.Length == 0 ? string.Empty : ", " + extraSections) + " }");

    private static ServiceProvider BuildProvider(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddConCalConfiguration(configuration);
        return services.BuildServiceProvider();
    }

    private static ConCalOptions BindAndValidate(IConfiguration configuration)
    {
        using var provider = BuildProvider(configuration);
        provider.GetRequiredService<IStartupValidator>().Validate();
        return provider.GetRequiredService<IOptions<ConCalOptions>>().Value;
    }

    // ---------------------------------------------------------------- committed appsettings.json (AC-4)

    [Fact]
    public void CommittedAppSettings_BindsEverySection5_2Value_AndPassesValidateOnStart()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(CommittedAppSettingsPath, optional: false, reloadOnChange: false)
            .Build();

        var options = BindAndValidate(configuration);

        options.Database.ClementineDbPath.Should().Be("/path/to/clementine.db");
        options.Database.OutputDbPath.Should().Be("./music_connections.db");

        options.Collections.PathMatchTokens.Should().Equal(DefaultTokens);
        options.Collections.PathMatchTokens.Should().HaveCount(3);
        options.Collections.CaseSensitive.Should().BeFalse();

        options.Filtering.VariousArtistsIgnoreList.Should().Equal(DefaultIgnoreList);
        options.Filtering.VariousArtistsIgnoreList.Should().HaveCount(6);

        options.Llm.Model.Should().Be("gemini-3.5-flash-lite");
        options.Llm.CreditBatchSize.Should().Be(100);
        options.Llm.AlbumBatchSize.Should().Be(100);
        options.Llm.TrackBatchSize.Should().Be(50);
        options.Llm.MaxConcurrency.Should().Be(2);
        options.Llm.RequestTimeoutSeconds.Should().Be(60);
        options.Llm.MinDelayBetweenRequestsMs.Should().Be(250);
        options.Llm.MaxConsecutiveBatchFailures.Should().Be(5);
        options.Llm.Retry.MaxRetries.Should().Be(5);
        options.Llm.Retry.InitialBackoffMs.Should().Be(1000);
        options.Llm.Retry.MaxBackoffMs.Should().Be(60000);
        options.Llm.Retry.UseJitter.Should().BeTrue();

        options.Normalization.RunPass2OnCompletion.Should().BeTrue();
        options.Normalization.StripLeadingTheForMatching.Should().BeFalse();

        options.Logging.MinimumLevel.Should().Be("Information");
        options.Logging.ProgressReportEveryNBatches.Should().Be(1);
    }

    // ---------------------------------------------------------------- DI registration

    [Fact]
    public void AddConCalConfiguration_RegistersValidatorAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddConCalConfiguration(FromSections(string.Empty));

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IValidateOptions<ConCalOptions>)
            && d.ImplementationType == typeof(ConCalOptionsValidator)
            && d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConCalConfiguration_RegistersStartupValidator()
    {
        using var provider = BuildProvider(FromSections(string.Empty));

        provider.GetService<IStartupValidator>().Should().NotBeNull();
    }

    [Fact]
    public void ValidateOnStart_ThrowsWithEveryFailure_WhenConfigurationIsInvalid()
    {
        var configuration = FromJson("""
            {
              "Database": { "ClementineDbPath": "", "OutputDbPath": "./music_connections.db" },
              "Llm": { "Model": " ", "Retry": { "InitialBackoffMs": 0 } },
              "Logging": { "MinimumLevel": "999" }
            }
            """);
        using var provider = BuildProvider(configuration);

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().BeEquivalentTo(
                "Database:ClementineDbPath must not be empty or whitespace.",
                "Llm:Model must not be empty or whitespace.",
                "Llm:Retry:InitialBackoffMs must be greater than or equal to 1.",
                "Logging:MinimumLevel must be one of: Trace, Debug, Information, Warning, Error, Critical, None.");
    }

    [Fact]
    public void ValidateOnStart_ThrowsForMissingClementinePath_WhenConfigurationIsEmpty()
    {
        using var provider = BuildProvider(FromJson("{}"));

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().BeEquivalentTo("Database:ClementineDbPath must not be empty or whitespace.");
    }

    [Fact]
    public void ResolvingOptionsValue_ThrowsForInvalidConfiguration()
    {
        using var provider = BuildProvider(FromSections("\"Logging\": { \"ProgressReportEveryNBatches\": 0 }"));

        var act = () => provider.GetRequiredService<IOptions<ConCalOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().BeEquivalentTo("Logging:ProgressReportEveryNBatches must be greater than or equal to 1.");
    }

    [Fact]
    public void BindsScalarOverrides_FromConfiguration()
    {
        var options = BindAndValidate(FromSections("""
            "Collections": { "CaseSensitive": true },
            "Llm": { "Model": "custom-model", "MaxConcurrency": 7, "Retry": { "UseJitter": false, "MaxBackoffMs": 2000 } },
            "Normalization": { "RunPass2OnCompletion": false, "StripLeadingTheForMatching": true },
            "Logging": { "MinimumLevel": "warning", "ProgressReportEveryNBatches": 10 }
            """));

        options.Database.ClementineDbPath.Should().Be("/data/clementine.db");
        options.Database.OutputDbPath.Should().Be("/data/out.db");
        options.Collections.CaseSensitive.Should().BeTrue();
        options.Llm.Model.Should().Be("custom-model");
        options.Llm.MaxConcurrency.Should().Be(7);
        options.Llm.CreditBatchSize.Should().Be(100);
        options.Llm.Retry.UseJitter.Should().BeFalse();
        options.Llm.Retry.MaxBackoffMs.Should().Be(2000);
        options.Llm.Retry.InitialBackoffMs.Should().Be(1000);
        options.Normalization.RunPass2OnCompletion.Should().BeFalse();
        options.Normalization.StripLeadingTheForMatching.Should().BeTrue();
        options.Logging.MinimumLevel.Should().Be("warning");
        options.Logging.ProgressReportEveryNBatches.Should().Be(10);
    }

    // ---------------------------------------------------------------- JSON provider characterization (D8)

    [Fact]
    public void JsonProvider_ExposesEmptyArrayKeyAmongParentChildren()
    {
        // Observed on .NET 10 (Microsoft.Extensions.Configuration.Json 10.0.15): an empty JSON array
        // surfaces as a child key with an empty-string value and no children of its own.
        var configuration = FromJson("{ \"Collections\": { \"PathMatchTokens\": [] } }");

        configuration.GetSection("Collections").GetChildren().Select(c => c.Key)
            .Should().Contain("PathMatchTokens");
        configuration.GetSection("Collections:PathMatchTokens").GetChildren().Should().BeEmpty();
    }

    // ---------------------------------------------------------------- PathMatchTokens: replace-not-append

    [Fact]
    public void PathMatchTokens_EmptyArray_BindsToEmptyList_AndPassesValidation()
    {
        var options = BindAndValidate(FromSections("\"Collections\": { \"PathMatchTokens\": [] }"));

        options.Collections.PathMatchTokens.Should().BeEmpty();
    }

    [Fact]
    public void PathMatchTokens_AbsentKeyWithSectionPresent_KeepsDefaults()
    {
        var options = BindAndValidate(FromSections("\"Collections\": { \"CaseSensitive\": true }"));

        options.Collections.PathMatchTokens.Should().Equal(DefaultTokens);
        options.Collections.CaseSensitive.Should().BeTrue();
    }

    [Fact]
    public void PathMatchTokens_AbsentSection_KeepsDefaults()
    {
        var options = BindAndValidate(FromSections(string.Empty));

        options.Collections.PathMatchTokens.Should().Equal(DefaultTokens);
    }

    [Fact]
    public void PathMatchTokens_SingleValue_ReplacesDefaultsExactly()
    {
        var options = BindAndValidate(FromSections("\"Collections\": { \"PathMatchTokens\": [\"X\"] }"));

        options.Collections.PathMatchTokens.Should().Equal("X");
    }

    [Fact]
    public void PathMatchTokens_ListOverlappingDefaults_IsUsedExactlyWithoutDuplicates()
    {
        var options = BindAndValidate(
            FromSections("\"Collections\": { \"PathMatchTokens\": [\"SXSW\", \"Ministry\", \"Pop-Compilations\", \"Fabric\"] }"));

        options.Collections.PathMatchTokens.Should().Equal("SXSW", "Ministry", "Pop-Compilations", "Fabric");
    }

    [Fact]
    public void PathMatchTokens_BlankElement_FailsValidateOnStartNamingIndex()
    {
        using var provider = BuildProvider(FromSections("\"Collections\": { \"PathMatchTokens\": [\"SXSW\", \" \"] }"));

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().BeEquivalentTo("Collections:PathMatchTokens[1] must not be empty or whitespace.");
    }

    // ---------------------------------------------------------------- VariousArtistsIgnoreList: replace-not-append

    [Fact]
    public void VariousArtistsIgnoreList_EmptyArray_BindsToEmptyList_AndPassesValidation()
    {
        var options = BindAndValidate(FromSections("\"Filtering\": { \"VariousArtistsIgnoreList\": [] }"));

        options.Filtering.VariousArtistsIgnoreList.Should().BeEmpty();
    }

    [Fact]
    public void VariousArtistsIgnoreList_AbsentKeyWithSectionPresent_KeepsDefaults()
    {
        var options = BindAndValidate(FromSections("\"Filtering\": { \"Unrelated\": 1 }"));

        options.Filtering.VariousArtistsIgnoreList.Should().Equal(DefaultIgnoreList);
    }

    [Fact]
    public void VariousArtistsIgnoreList_AbsentSection_KeepsDefaults()
    {
        var options = BindAndValidate(FromSections(string.Empty));

        options.Filtering.VariousArtistsIgnoreList.Should().Equal(DefaultIgnoreList);
    }

    [Fact]
    public void VariousArtistsIgnoreList_SingleValue_ReplacesDefaultsExactly()
    {
        var options = BindAndValidate(FromSections("\"Filtering\": { \"VariousArtistsIgnoreList\": [\"X\"] }"));

        options.Filtering.VariousArtistsIgnoreList.Should().Equal("X");
    }

    [Fact]
    public void VariousArtistsIgnoreList_ListOverlappingDefaults_IsUsedExactlyWithoutDuplicates()
    {
        var options = BindAndValidate(
            FromSections("\"Filtering\": { \"VariousArtistsIgnoreList\": [\"Various Artists\", \"Sampler\", \"VA\"] }"));

        options.Filtering.VariousArtistsIgnoreList.Should().Equal("Various Artists", "Sampler", "VA");
    }

    [Fact]
    public void VariousArtistsIgnoreList_BlankElement_FailsValidateOnStartNamingIndex()
    {
        using var provider = BuildProvider(FromSections("\"Filtering\": { \"VariousArtistsIgnoreList\": [\"\", \"VA\"] }"));

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().BeEquivalentTo("Filtering:VariousArtistsIgnoreList[0] must not be empty or whitespace.");
    }

    // ---------------------------------------------------------------- the two lists are strictly independent

    [Fact]
    public void EmptyPathMatchTokens_DoesNotAffectVariousArtistsIgnoreList()
    {
        var options = BindAndValidate(FromSections("\"Collections\": { \"PathMatchTokens\": [] }"));

        options.Collections.PathMatchTokens.Should().BeEmpty();
        options.Filtering.VariousArtistsIgnoreList.Should().Equal(DefaultIgnoreList);
    }

    [Fact]
    public void EmptyVariousArtistsIgnoreList_DoesNotAffectPathMatchTokens()
    {
        var options = BindAndValidate(FromSections("\"Filtering\": { \"VariousArtistsIgnoreList\": [] }"));

        options.Filtering.VariousArtistsIgnoreList.Should().BeEmpty();
        options.Collections.PathMatchTokens.Should().Equal(DefaultTokens);
    }

    [Fact]
    public void ProvidedPathMatchTokens_DoesNotAffectVariousArtistsIgnoreList()
    {
        var options = BindAndValidate(FromSections("\"Collections\": { \"PathMatchTokens\": [\"X\"] }"));

        options.Collections.PathMatchTokens.Should().Equal("X");
        options.Filtering.VariousArtistsIgnoreList.Should().Equal(DefaultIgnoreList);
    }

    [Fact]
    public void ProvidedVariousArtistsIgnoreList_DoesNotAffectPathMatchTokens()
    {
        var options = BindAndValidate(FromSections("\"Filtering\": { \"VariousArtistsIgnoreList\": [\"X\"] }"));

        options.Filtering.VariousArtistsIgnoreList.Should().Equal("X");
        options.Collections.PathMatchTokens.Should().Equal(DefaultTokens);
    }

    [Fact]
    public void BothListsProvidedWithDifferentValues_EachGetsOnlyItsOwnValues()
    {
        var options = BindAndValidate(FromSections("""
            "Collections": { "PathMatchTokens": ["TokenA", "TokenB"] },
            "Filtering": { "VariousArtistsIgnoreList": ["IgnoreA"] }
            """));

        options.Collections.PathMatchTokens.Should().Equal("TokenA", "TokenB");
        options.Filtering.VariousArtistsIgnoreList.Should().Equal("IgnoreA");
    }

    [Fact]
    public void OneListEmptyAndTheOtherProvided_AreBoundIndependently()
    {
        var options = BindAndValidate(FromSections("""
            "Collections": { "PathMatchTokens": [] },
            "Filtering": { "VariousArtistsIgnoreList": ["IgnoreA", "IgnoreB"] }
            """));

        options.Collections.PathMatchTokens.Should().BeEmpty();
        options.Filtering.VariousArtistsIgnoreList.Should().Equal("IgnoreA", "IgnoreB");
    }

    [Fact]
    public void BothListsEmpty_BindToEmptyLists_AndPassValidation()
    {
        var options = BindAndValidate(FromSections("""
            "Collections": { "PathMatchTokens": [] },
            "Filtering": { "VariousArtistsIgnoreList": [] }
            """));

        options.Collections.PathMatchTokens.Should().BeEmpty();
        options.Filtering.VariousArtistsIgnoreList.Should().BeEmpty();
    }

    [Fact]
    public void ListKeyUnderWrongSection_IsIgnoredByTheOtherList()
    {
        // A PathMatchTokens key placed under Filtering (and vice versa) must not leak into the other list.
        var options = BindAndValidate(FromSections("""
            "Collections": { "VariousArtistsIgnoreList": ["Wrong"] },
            "Filtering": { "PathMatchTokens": ["Wrong"] }
            """));

        options.Collections.PathMatchTokens.Should().Equal(DefaultTokens);
        options.Filtering.VariousArtistsIgnoreList.Should().Equal(DefaultIgnoreList);
    }

    [Fact]
    public void ProvidedLists_AreReplacedNotAppended_AcrossRepeatedResolution()
    {
        using var provider = BuildProvider(FromSections("""
            "Collections": { "PathMatchTokens": ["X"] },
            "Filtering": { "VariousArtistsIgnoreList": ["Y"] }
            """));

        var monitor = provider.GetRequiredService<IOptionsMonitor<ConCalOptions>>();
        var first = monitor.CurrentValue;
        var snapshot = provider.CreateScope().ServiceProvider.GetRequiredService<IOptionsSnapshot<ConCalOptions>>().Value;

        first.Collections.PathMatchTokens.Should().Equal("X");
        first.Filtering.VariousArtistsIgnoreList.Should().Equal("Y");
        snapshot.Collections.PathMatchTokens.Should().Equal("X");
        snapshot.Filtering.VariousArtistsIgnoreList.Should().Equal("Y");
    }
}
