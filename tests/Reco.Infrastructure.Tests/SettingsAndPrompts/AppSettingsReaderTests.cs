// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #41, Epic #2 FR-4.2):
//
//   internal sealed class AppSettingsReader(IAppSettingsRepository repository, IConfiguration configuration)
//       : IAppSettingsReader
//
//   GetStringAsync(key, fallback):
//     1. non-blank app_settings value
//     2. else, ONLY for key.IsSecret, non-blank configuration[key.Value]
//     3. else fallback
//   GetIntAsync / GetDoubleAsync (NumberStyles.Any) / GetBoolAsync: invariant culture; blank or
//   unparsable → fallback. Every call reads the repository (no caching).
// ─────────────────────────────────────────────────────────────────────────────

using System.Globalization;
using Microsoft.Extensions.Configuration;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.SettingsAndPrompts;

public sealed class AppSettingsReaderTests
{
    private static readonly DateTimeOffset Stamp = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly SettingKey GeminiApiKey = SettingKey.Create(AppSettingKeys.GeminiApiKey);
    private static readonly SettingKey GeminiModel = SettingKey.Create(AppSettingKeys.GeminiModel);

    private readonly IAppSettingsRepository _repository = Substitute.For<IAppSettingsRepository>();

    private static IConfiguration Configuration(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Key, v.Value)))
            .Build();

    private AppSettingsReader CreateReader(IConfiguration? configuration = null) =>
        new(_repository, configuration ?? Configuration());

    private void Store(SettingKey key, string value) =>
        _repository.GetAsync(key, Arg.Any<CancellationToken>()).Returns(AppSetting.Create(key, value, Stamp));

    // ── Guards ────────────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullRepository_Throws()
    {
        var act = () => new AppSettingsReader(null!, Configuration());

        act.Should().Throw<ArgumentNullException>().WithParameterName("repository");
    }

    [Fact]
    public void Constructor_NullConfiguration_Throws()
    {
        var act = () => new AppSettingsReader(_repository, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("configuration");
    }

    [Fact]
    public void Reader_ImplementsThePort() =>
        CreateReader().Should().BeAssignableTo<IAppSettingsReader>();

    [Fact]
    public async Task GetStringAsync_NullKey_Throws()
    {
        var act = () => CreateReader().GetStringAsync(null!, "fallback");

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("key");
    }

    // ── GetStringAsync precedence ─────────────────────────────────────────────

    [Fact]
    public async Task GetStringAsync_DbValue_WinsOverConfigurationAndFallback_ForASecret()
    {
        Store(GeminiApiKey, "db-key");
        var reader = CreateReader(Configuration((AppSettingKeys.GeminiApiKey, "env-key")));

        (await reader.GetStringAsync(GeminiApiKey, "fallback")).Should().Be("db-key");
    }

    [Fact]
    public async Task GetStringAsync_DbValue_IsReturnedVerbatim_ForANonSecret()
    {
        Store(GeminiModel, "  gemini-x  ");

        (await CreateReader().GetStringAsync(GeminiModel, "fallback")).Should().Be("  gemini-x  ");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetStringAsync_SecretWithMissingOrBlankDbValue_FallsBackToConfiguration(string? dbValue)
    {
        if (dbValue is not null) Store(GeminiApiKey, dbValue);
        var reader = CreateReader(Configuration((AppSettingKeys.GeminiApiKey, "env-gemini")));

        (await reader.GetStringAsync(GeminiApiKey, "fallback")).Should().Be("env-gemini");
    }

    [Fact]
    public async Task GetStringAsync_SecretKeyLookup_UsesTheKeyAsGiven_AndConfigurationIsCaseInsensitive()
    {
        var reader = CreateReader(Configuration(("GEMINI_API_KEY", "env-gemini")));

        (await reader.GetStringAsync(SettingKey.Create("gemini_api_key"), "fallback")).Should().Be("env-gemini");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetStringAsync_SecretWithNoDbAndBlankConfiguration_ReturnsFallback(string? configValue)
    {
        var reader = CreateReader(Configuration((AppSettingKeys.GeminiApiKey, configValue)));

        (await reader.GetStringAsync(GeminiApiKey, "fallback")).Should().Be("fallback");
    }

    [Fact]
    public async Task GetStringAsync_NonSecret_NeverReadsConfiguration()
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration[Arg.Any<string>()].Returns("env-value");
        var reader = CreateReader(configuration);

        (await reader.GetStringAsync(GeminiModel, "fallback")).Should().Be("fallback");
        _ = configuration.DidNotReceive()[Arg.Any<string>()];
    }

    [Fact]
    public async Task GetStringAsync_LegacyLastFmKey_IsNoLongerASecret_SoConfigurationIsIgnored()
    {
        // Epic #83: LASTFM_API_KEY lost its secret status, so an env var never resurrects it.
        var reader = CreateReader(Configuration(("LASTFM_API_KEY", "env-lastfm")));

        (await reader.GetStringAsync(SettingKey.Create("LASTFM_API_KEY"), "fallback")).Should().Be("fallback");
    }

    [Fact]
    public async Task GetStringAsync_NonSecretWithBlankDbValue_ReturnsFallback_EvenWhenConfigured()
    {
        Store(GeminiModel, " ");
        var reader = CreateReader(Configuration((AppSettingKeys.GeminiModel, "env-model")));

        (await reader.GetStringAsync(GeminiModel, "fallback")).Should().Be("fallback");
    }

    [Fact]
    public async Task GetStringAsync_ReadsTheRepositoryOnEveryCall_AndForwardsTheToken()
    {
        using var cts = new CancellationTokenSource();
        _repository.GetAsync(GeminiModel, cts.Token).Returns(
            AppSetting.Create(GeminiModel, "first", Stamp),
            AppSetting.Create(GeminiModel, "second", Stamp));
        var reader = CreateReader();

        (await reader.GetStringAsync(GeminiModel, "fallback", cts.Token)).Should().Be("first");
        (await reader.GetStringAsync(GeminiModel, "fallback", cts.Token)).Should().Be("second");
        await _repository.Received(2).GetAsync(GeminiModel, cts.Token);
    }

    // ── GetIntAsync ───────────────────────────────────────────────────────────

    [Theory]
    [InlineData("42", 42)]
    [InlineData(" -7 ", -7)]
    [InlineData("+15", 15)]
    public async Task GetIntAsync_ParsableValue_IsParsed(string stored, int expected)
    {
        Store(GeminiModel, stored);

        (await CreateReader().GetIntAsync(GeminiModel, 99)).Should().Be(expected);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("1,000")]
    [InlineData("99999999999")]
    [InlineData("  ")]
    public async Task GetIntAsync_UnparsableOrBlankValue_ReturnsFallback(string stored)
    {
        Store(GeminiModel, stored);

        (await CreateReader().GetIntAsync(GeminiModel, 99)).Should().Be(99);
    }

    [Fact]
    public async Task GetIntAsync_MissingValue_ReturnsFallback() =>
        (await CreateReader().GetIntAsync(GeminiModel, 25)).Should().Be(25);

    [Fact]
    public async Task GetIntAsync_SecretFromConfiguration_IsParsed() =>
        (await CreateReader(Configuration((AppSettingKeys.GeminiApiKey, "12"))).GetIntAsync(GeminiApiKey, 0))
            .Should().Be(12);

    // ── GetDoubleAsync ────────────────────────────────────────────────────────

    [Theory]
    [InlineData("0.75", 0.75)]
    [InlineData("1e3", 1000d)]
    [InlineData(" 2 ", 2d)]
    [InlineData("1,000.5", 1000.5)]
    public async Task GetDoubleAsync_ParsableValue_IsParsedInvariantly(string stored, double expected)
    {
        Store(GeminiModel, stored);

        (await CreateReader().GetDoubleAsync(GeminiModel, 9.9)).Should().Be(expected);
    }

    [Fact]
    public async Task GetDoubleAsync_IgnoresTheCurrentCulture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            Store(GeminiModel, "0.75");

            (await CreateReader().GetDoubleAsync(GeminiModel, 9.9)).Should().Be(0.75);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0.7.5")]
    [InlineData(" ")]
    public async Task GetDoubleAsync_UnparsableOrBlankValue_ReturnsFallback(string stored)
    {
        Store(GeminiModel, stored);

        (await CreateReader().GetDoubleAsync(GeminiModel, 9.9)).Should().Be(9.9);
    }

    [Fact]
    public async Task GetDoubleAsync_MissingValue_ReturnsFallback() =>
        (await CreateReader().GetDoubleAsync(GeminiModel, 0.5)).Should().Be(0.5);

    // ── GetBoolAsync ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData(" True ", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    public async Task GetBoolAsync_ParsableValue_IsParsedCaseInsensitively(string stored, bool expected)
    {
        Store(GeminiModel, stored);

        (await CreateReader().GetBoolAsync(GeminiModel, !expected)).Should().Be(expected);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    [InlineData("  ")]
    public async Task GetBoolAsync_UnparsableOrBlankValue_ReturnsFallback(string stored)
    {
        Store(GeminiModel, stored);

        (await CreateReader().GetBoolAsync(GeminiModel, true)).Should().BeTrue();
        (await CreateReader().GetBoolAsync(GeminiModel, false)).Should().BeFalse();
    }

    [Fact]
    public async Task GetBoolAsync_MissingValue_ReturnsFallback() =>
        (await CreateReader().GetBoolAsync(GeminiModel, true)).Should().BeTrue();
}
