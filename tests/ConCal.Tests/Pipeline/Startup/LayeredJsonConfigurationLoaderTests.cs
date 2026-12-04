using System.Text.Json.Nodes;
using ConCal.Configuration;
using ConCal.Pipeline.Startup;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Pipeline.Startup;

/// <summary>Epic #97 FR-2 / AC-2: layered appsettings loading with whole-array replacement.</summary>
public sealed class LayeredJsonConfigurationLoaderTests : IDisposable
{
    private const string Sentinel = "SENTINEL_SECRET_CONTENT_42";

    private const string BaseJson = """
        {
          "Database": { "ClementineDbPath": "clementine.db", "OutputDbPath": "./music_connections.db" },
          "Collections": { "PathMatchTokens": ["Pop-Compilations", "SXSW", "Late Night Tales"], "CaseSensitive": false },
          "Filtering": { "VariousArtistsIgnoreList": ["VA", "V.A.", "Various"] },
          "Llm": {
            "Model": "gemini-3.5-flash-lite",
            "CreditBatchSize": 100,
            "Retry": { "MaxRetries": 5, "InitialBackoffMs": 1000, "MaxBackoffMs": 60000 }
          },
          "Logging": { "MinimumLevel": "Information", "ProgressReportEveryNBatches": 1 }
        }
        """;

    private readonly TempConfigDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private static ConCalOptions Bind(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddConCalConfiguration(configuration);
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ConCalOptions>>().Value;
    }

    private ConCalOptions LoadAndBind(string localJson)
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal(localJson);
        return Bind(LayeredJsonConfigurationLoader.Load(_dir.Path).Configuration);
    }

    private ConfigurationLoadException LoadFails()
    {
        var act = () => LayeredJsonConfigurationLoader.Load(_dir.Path);
        return act.Should().Throw<ConfigurationLoadException>().Which;
    }

    // ---- Array replacement (AC-2), bound end-to-end through AddConCalConfiguration ----

    [Fact]
    public void Local_PathMatchTokens_ReplacesBaseArrayWhole()
        => LoadAndBind("""{ "Collections": { "PathMatchTokens": ["Custom"] } }""")
            .Collections.PathMatchTokens.Should().Equal("Custom");

    [Fact]
    public void Local_EmptyPathMatchTokens_GivesEmptyList()
        => LoadAndBind("""{ "Collections": { "PathMatchTokens": [] } }""")
            .Collections.PathMatchTokens.Should().BeEmpty();

    [Fact]
    public void Local_VariousArtistsIgnoreList_ReplacesBaseArrayWhole()
        => LoadAndBind("""{ "Filtering": { "VariousArtistsIgnoreList": ["Custom"] } }""")
            .Filtering.VariousArtistsIgnoreList.Should().Equal("Custom");

    [Fact]
    public void Local_EmptyVariousArtistsIgnoreList_GivesEmptyList()
        => LoadAndBind("""{ "Filtering": { "VariousArtistsIgnoreList": [] } }""")
            .Filtering.VariousArtistsIgnoreList.Should().BeEmpty();

    [Fact]
    public void Local_LongerArray_GivesExactlyLocalArray()
        => LoadAndBind("""{ "Filtering": { "VariousArtistsIgnoreList": ["a", "b", "c", "d", "e"] } }""")
            .Filtering.VariousArtistsIgnoreList.Should().Equal("a", "b", "c", "d", "e");

    [Fact]
    public void Base_Only_BindsBaseArrays()
    {
        _dir.WriteBase(BaseJson);

        var options = Bind(LayeredJsonConfigurationLoader.Load(_dir.Path).Configuration);

        options.Collections.PathMatchTokens.Should().Equal("Pop-Compilations", "SXSW", "Late Night Tales");
        options.Filtering.VariousArtistsIgnoreList.Should().Equal("VA", "V.A.", "Various");
    }

    // ---- Object merge semantics ----

    [Fact]
    public void Local_OmittedKeysAndSiblingScalars_KeepBaseValues()
    {
        var options = LoadAndBind("""{ "Llm": { "Model": "local-model" } }""");

        options.Llm.Model.Should().Be("local-model");
        options.Llm.CreditBatchSize.Should().Be(100);
        options.Collections.PathMatchTokens.Should().Equal("Pop-Compilations", "SXSW", "Late Night Tales");
        options.Logging.MinimumLevel.Should().Be("Information");
    }

    [Fact]
    public void Local_NestedObject_MergesAndKeepsBaseSiblings()
    {
        var options = LoadAndBind("""{ "Llm": { "Retry": { "MaxRetries": 2 } } }""");

        options.Llm.Retry.MaxRetries.Should().Be(2);
        options.Llm.Retry.InitialBackoffMs.Should().Be(1000);
        options.Llm.Retry.MaxBackoffMs.Should().Be(60000);
        options.Llm.Model.Should().Be("gemini-3.5-flash-lite");
    }

    [Fact]
    public void Local_MixedCaseKeys_OverrideBase()
    {
        var options = LoadAndBind("""{ "llm": { "model": "lower-case-model" } }""");

        options.Llm.Model.Should().Be("lower-case-model");
        options.Llm.CreditBatchSize.Should().Be(100);
    }

    [Fact]
    public void Local_NewKey_IsAdded()
        => LoadAndBind("""{ "Normalization": { "RunPass2OnCompletion": false } }""")
            .Normalization.RunPass2OnCompletion.Should().BeFalse();

    [Fact]
    public void MergeInto_ObjectReplacedByScalar_OverlayWins()
    {
        var target = (JsonObject)JsonNode.Parse("""{ "A": { "B": 1 }, "C": 3 }""")!;
        var overlay = (JsonObject)JsonNode.Parse("""{ "A": 5 }""")!;

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target.ToJsonString().Should().Be("""{"A":5,"C":3}""");
    }

    [Fact]
    public void MergeInto_ScalarReplacedByObject_OverlayWins()
    {
        var target = (JsonObject)JsonNode.Parse("""{ "A": 5 }""")!;
        var overlay = (JsonObject)JsonNode.Parse("""{ "A": { "B": 1 } }""")!;

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target.ToJsonString().Should().Be("""{"A":{"B":1}}""");
    }

    [Fact]
    public void MergeInto_NullOverlay_ReplacesTargetValue()
    {
        var target = (JsonObject)JsonNode.Parse("""{ "A": [1, 2, 3] }""")!;
        var overlay = (JsonObject)JsonNode.Parse("""{ "A": null }""")!;

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target.ToJsonString().Should().Be("""{"A":null}""");
    }

    [Fact]
    public void MergeInto_NewKeys_AreAddedIncludingNull()
    {
        var target = (JsonObject)JsonNode.Parse("""{ "A": 1 }""")!;
        var overlay = (JsonObject)JsonNode.Parse("""{ "B": null, "C": { "D": 2 } }""")!;

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target.ToJsonString().Should().Be("""{"A":1,"B":null,"C":{"D":2}}""");
    }

    [Fact]
    public void MergeInto_ShorterArray_ReplacesWhole()
    {
        var target = (JsonObject)JsonNode.Parse("""{ "A": [1, 2, 3] }""")!;
        var overlay = (JsonObject)JsonNode.Parse("""{ "A": [9] }""")!;

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target.ToJsonString().Should().Be("""{"A":[9]}""");
    }

    [Fact]
    public void MergeInto_ReplacedKey_KeepsBaseCasing()
    {
        var target = new JsonObject { ["Model"] = "base" };
        var overlay = new JsonObject { ["MODEL"] = "local" };

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target.ToJsonString().Should().Be("""{"Model":"local"}""");
    }

    [Fact]
    public void MergeInto_ClonesOverlayValues()
    {
        var target = new JsonObject();
        var overlay = new JsonObject { ["A"] = new JsonArray(1, 2) };

        LayeredJsonConfigurationLoader.MergeInto(target, overlay);

        target["A"].Should().NotBeSameAs(overlay["A"]);
        target.ToJsonString().Should().Be("""{"A":[1,2]}""");
    }

    // ---- Lenient JSON ----

    [Fact]
    public void CommentsAndTrailingCommas_AreAcceptedInBothFiles()
    {
        _dir.WriteBase("""
            {
              // line comment
              "Database": { "ClementineDbPath": "c.db", "OutputDbPath": "o.db", },
              /* block comment */
              "Llm": { "Model": "base-model", },
            }
            """);
        _dir.WriteLocal("""
            {
              /* block */ "Llm": { "Model": "local-model", }, // trailing
            }
            """);

        var options = Bind(LayeredJsonConfigurationLoader.Load(_dir.Path).Configuration);

        options.Llm.Model.Should().Be("local-model");
    }

    // ---- LoadedFiles ----

    [Fact]
    public void LoadedFiles_BaseOnly_ListsBaseFile()
    {
        _dir.WriteBase(BaseJson);

        LayeredJsonConfigurationLoader.Load(_dir.Path).LoadedFiles.Should().Equal("appsettings.json");
    }

    [Fact]
    public void LoadedFiles_WithLocal_ListsBothFiles()
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal("{}");

        LayeredJsonConfigurationLoader.Load(_dir.Path).LoadedFiles
            .Should().Equal("appsettings.json", "appsettings.Local.json");
    }

    // ---- Error paths ----

    [Fact]
    public void MissingBaseFile_Throws_WithSanitizedBaseDirectory()
    {
        var ex = LoadFails();

        ex.Message.Should().Be($"appsettings.json was not found next to the ConCal executable ({_dir.Path}).");
    }

    [Fact]
    public void MissingBaseFile_SanitizesControlCharactersInBaseDirectory()
    {
        var weird = Path.Combine(_dir.Path, "a\u001bb");

        var act = () => LayeredJsonConfigurationLoader.Load(weird);

        act.Should().Throw<ConfigurationLoadException>().Which.Message.Should().NotContain("\u001b");
    }

    [Fact]
    public void MalformedBaseJson_Throws_WithPositionAndNoContent()
    {
        _dir.WriteBase("{\n  \"A\": " + Sentinel + "\n}");

        var ex = LoadFails();

        ex.Message.Should().Be("appsettings.json is not valid JSON (line 2, position 8).");
        ex.Message.Should().NotContain(Sentinel);
    }

    [Fact]
    public void MalformedLocalJson_Throws_NamingLocalFile()
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal("{ \"A\": " + Sentinel + " }");

        var ex = LoadFails();

        ex.Message.Should().StartWith("appsettings.Local.json is not valid JSON (line 1, position ");
        ex.Message.Should().NotContain(Sentinel);
    }

    [Theory]
    [InlineData("[1, 2]")]
    [InlineData("42")]
    [InlineData("\"" + Sentinel + "\"")]
    [InlineData("null")]
    public void NonObjectRoot_Throws(string json)
    {
        _dir.WriteBase(json);

        var ex = LoadFails();

        ex.Message.Should().Be("appsettings.json must contain a JSON object at its root.");
        ex.Message.Should().NotContain(Sentinel);
    }

    [Fact]
    public void NonObjectLocalRoot_Throws_NamingLocalFile()
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal("[]");

        LoadFails().Message.Should().Be("appsettings.Local.json must contain a JSON object at its root.");
    }

    [Theory]
    [InlineData("""{ "A": 1, "A": 2 }""")]
    [InlineData("""{ "Llm": { "Model": "x", "model": "y" } }""")]
    [InlineData("""{ "List": [ { "K": 1, "k": 2 } ] }""")]
    public void DuplicatePropertyNames_Throw(string json)
    {
        _dir.WriteBase(json);

        LoadFails().Message.Should().Be("appsettings.json contains duplicate property names.");
    }

    [Fact]
    public void DuplicatePropertyNamesInLocal_Throw_NamingLocalFile()
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal("""{ "X": 1, "x": 2 }""");

        LoadFails().Message.Should().Be("appsettings.Local.json contains duplicate property names.");
    }

    [Fact]
    public void UnreadableFile_Throws_CouldNotBeRead()
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal("{ \"Note\": \"" + Sentinel + "\" }");

        ConfigurationLoadException ex;
        using (new FileStream(_dir.LocalFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            ex = LoadFails();
        }

        ex.Message.Should().Be("appsettings.Local.json could not be read.");
        ex.Message.Should().NotContain(Sentinel);
    }

    [Fact]
    public void UnauthorizedAccess_Throws_CouldNotBeRead()
    {
        _dir.WriteBase(BaseJson);

        var act = () => LayeredJsonConfigurationLoader.Load(
            _dir.Path, _ => throw new UnauthorizedAccessException(Sentinel));

        act.Should().Throw<ConfigurationLoadException>()
            .Which.Message.Should().Be("appsettings.json could not be read.");
    }

    [Fact]
    public void IoFailureFromReader_Throws_CouldNotBeRead()
    {
        _dir.WriteBase(BaseJson);

        var act = () => LayeredJsonConfigurationLoader.Load(_dir.Path, _ => throw new IOException(Sentinel));

        act.Should().Throw<ConfigurationLoadException>()
            .Which.Message.Should().Be("appsettings.json could not be read.");
    }

    // ---- Path resolution through the loader ----

    [Fact]
    public void RelativeDbPath_ResolvesAgainstBaseDirectory()
    {
        _dir.WriteBase(BaseJson);

        var config = LayeredJsonConfigurationLoader.Load(_dir.Path).Configuration;

        config["Database:ClementineDbPath"].Should().Be(Path.Combine(_dir.Path, "clementine.db"));
        config["Database:OutputDbPath"].Should().Be(Path.Combine(_dir.Path, "music_connections.db"));
    }

    [Fact]
    public void InvalidDbPath_StaysRaw_AndPhase1ValidatorReportsIt()
    {
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal("""{ "Database": { "ClementineDbPath": "bad\u0000name.db" } }""");

        var config = LayeredJsonConfigurationLoader.Load(_dir.Path).Configuration;
        config["Database:ClementineDbPath"].Should().Be("bad\0name.db");

        var act = () => Bind(config);
        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().Contain("Database:ClementineDbPath is not a valid file path.");
    }

    [Fact]
    public void RelativePathCollidingWithAbsoluteOther_StillFailsPhase1CollisionCheck()
    {
        var absolute = Path.Combine(_dir.Path, "data", "same.db");
        _dir.WriteBase(BaseJson);
        _dir.WriteLocal(new JsonObject
        {
            ["Database"] = new JsonObject { ["ClementineDbPath"] = "data/same.db", ["OutputDbPath"] = absolute },
        }.ToJsonString());

        var act = () => Bind(LayeredJsonConfigurationLoader.Load(_dir.Path).Configuration);

        act.Should().Throw<OptionsValidationException>().Which.Failures.Should()
            .Contain("Database:OutputDbPath must not resolve to the same file as Database:ClementineDbPath.");
    }
}
