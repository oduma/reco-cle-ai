using System.Text.Json;
using ConCal.Tests.TestSupport;

namespace ConCal.Tests.Architecture;

/// <summary>Proves the committed <c>src/ConCal/appsettings.json</c> carries no secret-bearing keys (Epic #94 FR-2).</summary>
public class CommittedConfigurationTests
{
    internal static readonly string[] ForbiddenNameFragments =
        ["ApiKey", "GEMINI_API_KEY", "Secret", "Password", "Token", "Credential"];

    /// <summary>
    /// Exact JSON paths that match a forbidden fragment but are known not to hold secrets.
    /// <c>Collections:PathMatchTokens</c> is a list of folder-name match tokens (e.g. "SXSW"),
    /// not an authentication token. Keep this list as short as possible.
    /// </summary>
    internal static readonly string[] AllowedPaths = ["Collections:PathMatchTokens"];

    private static string AppSettingsPath => Path.Combine(RepositoryRoot.ConCalSourceDir, "appsettings.json");

    [Fact]
    public void AppSettings_HasNoSecretBearingPropertyNames()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(AppSettingsPath));

        var offenders = JsonSecretKeyScanner.FindForbiddenProperties(document.RootElement, ForbiddenNameFragments)
            .Where(p => !AllowedPaths.Contains(p, StringComparer.OrdinalIgnoreCase))
            .ToList();

        offenders.Should().BeEmpty(
            "committed appsettings.json must not contain secrets; offending properties in {0}: {1}",
            AppSettingsPath,
            string.Join(", ", offenders));
    }

    [Fact]
    public void AppSettings_AllowListedPathsStillExist()
    {
        // Keeps the allow-list honest: a stale entry would silently widen the exemption.
        using var document = JsonDocument.Parse(File.ReadAllText(AppSettingsPath));

        JsonSecretKeyScanner.EnumeratePropertyPaths(document.RootElement)
            .Should().Contain(AllowedPaths);
    }
}

/// <summary>Negative-path proof for <see cref="JsonSecretKeyScanner"/>.</summary>
public class JsonSecretKeyScannerTests
{
    [Theory]
    [InlineData("{\"Llm\":{\"ApiKey\":\"x\"}}", "Llm:ApiKey")]
    [InlineData("{\"GEMINI_API_KEY\":\"x\"}", "GEMINI_API_KEY")]
    [InlineData("{\"clientsecret\":\"x\"}", "clientsecret")]
    [InlineData("{\"Db\":{\"PASSWORD\":\"x\"}}", "Db:PASSWORD")]
    [InlineData("{\"AccessToken\":\"x\"}", "AccessToken")]
    [InlineData("{\"Credentials\":{}}", "Credentials")]
    [InlineData("{\"Providers\":[{\"Name\":\"a\"},{\"apikey\":\"x\"}]}", "Providers:1:apikey")]
    [InlineData("{\"Nested\":[[{\"Secret\":1}]]}", "Nested:0:0:Secret")]
    public void FindForbiddenProperties_DetectsSecretBearingNamesAnywhere(string json, string expectedPath)
    {
        using var document = JsonDocument.Parse(json);

        JsonSecretKeyScanner.FindForbiddenProperties(document.RootElement, CommittedConfigurationTests.ForbiddenNameFragments)
            .Should().Contain(expectedPath);
    }

    [Fact]
    public void FindForbiddenProperties_IgnoresValuesAndSafeNames()
    {
        using var document = JsonDocument.Parse(
            "{\"Model\":\"Token\",\"Tags\":[\"Secret\",1,true,null],\"Retry\":{\"MaxRetries\":5}}");

        JsonSecretKeyScanner.FindForbiddenProperties(document.RootElement, CommittedConfigurationTests.ForbiddenNameFragments)
            .Should().BeEmpty();
    }

    [Fact]
    public void EnumeratePropertyPaths_ReturnsColonSeparatedPaths()
    {
        using var document = JsonDocument.Parse("{\"A\":{\"B\":[{\"C\":1}]},\"D\":2}");

        JsonSecretKeyScanner.EnumeratePropertyPaths(document.RootElement)
            .Should().Equal("A", "A:B", "A:B:0:C", "D");
    }
}
