using System.Text.Json.Nodes;
using ConCal.Pipeline.Startup;

namespace ConCal.Tests.Pipeline.Startup;

/// <summary>Relative DB paths resolve against the executable directory, never the process working directory.</summary>
public sealed class DatabasePathResolverTests : IDisposable
{
    private readonly TempConfigDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private static JsonObject Root(string json) => (JsonObject)JsonNode.Parse(
        json, new JsonNodeOptions { PropertyNameCaseInsensitive = true })!;

    private void Resolve(JsonObject root) => DatabasePathResolver.Resolve(root, _dir.Path);

    [Fact]
    public void RelativePaths_ResolveAgainstBaseDirectory()
    {
        var root = Root("""{ "Database": { "ClementineDbPath": "  sub/c.db  ", "OutputDbPath": "./o.db" } }""");

        Resolve(root);

        root["Database"]!["ClementineDbPath"]!.GetValue<string>().Should().Be(Path.Combine(_dir.Path, "sub", "c.db"));
        root["Database"]!["OutputDbPath"]!.GetValue<string>().Should().Be(Path.Combine(_dir.Path, "o.db"));
    }

    [Fact]
    public void AbsolutePath_IsTrimmedOnly()
    {
        var absolute = Path.Combine(_dir.Path, "abs.db");
        var root = new JsonObject
        {
            ["Database"] = new JsonObject { ["ClementineDbPath"] = "  " + absolute + "\t" },
        };

        Resolve(root);

        root["Database"]!["ClementineDbPath"]!.GetValue<string>().Should().Be(absolute);
    }

    [Fact]
    public void KeysAreMatchedCaseInsensitively_EvenOnCaseSensitiveObjects()
    {
        var root = new JsonObject
        {
            ["database"] = new JsonObject { ["clementinedbpath"] = "c.db", ["OUTPUTDBPATH"] = "o.db" },
        };

        Resolve(root);

        root.ToJsonString().Should().Be(new JsonObject
        {
            ["database"] = new JsonObject
            {
                ["clementinedbpath"] = Path.Combine(_dir.Path, "c.db"),
                ["OUTPUTDBPATH"] = Path.Combine(_dir.Path, "o.db"),
            },
        }.ToJsonString());
    }

    [Fact]
    public void RootRelativePath_IsAnchoredToTheBaseDirectoryRoot_NotTheWorkingDirectory()
    {
        const string raw = @"\data\x.db";
        var root = new JsonObject { ["Database"] = new JsonObject { ["OutputDbPath"] = raw } };

        Resolve(root);

        // Windows: "\data\x.db" is rooted but not fully qualified (its drive would come from the working directory).
        // Elsewhere it is an ordinary relative file name. Either way it must end up fully qualified against _dir.
        var expected = OperatingSystem.IsWindows()
            ? Path.Combine(Path.GetPathRoot(_dir.Path)!, "data", "x.db")
            : Path.Combine(_dir.Path, raw);
        var resolved = root["Database"]!["OutputDbPath"]!.GetValue<string>();
        resolved.Should().Be(expected);
        Path.IsPathFullyQualified(resolved).Should().BeTrue();
    }

    [Fact]
    public void DriveRelativePath_IsAnchoredToTheBaseDirectory_NotTheWorkingDirectory()
    {
        // Same drive letter as the base directory (Windows) so the expectation is deterministic.
        var raw = (OperatingSystem.IsWindows() ? _dir.Path[..1] : "C") + @":data\x.db";
        var root = new JsonObject { ["Database"] = new JsonObject { ["ClementineDbPath"] = raw } };

        Resolve(root);

        // Windows: "C:data\x.db" is relative to drive C's current directory; elsewhere it is a relative file name.
        var expected = OperatingSystem.IsWindows()
            ? Path.Combine(_dir.Path, "data", "x.db")
            : Path.Combine(_dir.Path, raw);
        var resolved = root["Database"]!["ClementineDbPath"]!.GetValue<string>();
        resolved.Should().Be(expected);
        Path.IsPathFullyQualified(resolved).Should().BeTrue();
    }

    [Theory]
    [InlineData("""{ "Other": 1 }""")]
    [InlineData("""{ "Database": 5 }""")]
    [InlineData("""{ "Database": null }""")]
    [InlineData("""{ "Database": [ "c.db" ] }""")]
    [InlineData("""{ "Database": { } }""")]
    [InlineData("""{ "Database": { "ClementineDbPath": "   ", "OutputDbPath": "" } }""")]
    [InlineData("""{ "Database": { "ClementineDbPath": 12, "OutputDbPath": true } }""")]
    [InlineData("""{ "Database": { "ClementineDbPath": null, "OutputDbPath": { "x": "o.db" } } }""")]
    public void UnresolvableShapes_AreLeftUntouched(string json)
    {
        var root = Root(json);
        var before = root.ToJsonString();

        Resolve(root);

        root.ToJsonString().Should().Be(before);
    }

    [Fact]
    public void InvalidPath_KeepsRawValue()
    {
        var root = Root("""{ "Database": { "ClementineDbPath": "  bad\u0000.db " } }""");

        Resolve(root);

        root["Database"]!["ClementineDbPath"]!.GetValue<string>().Should().Be("  bad\0.db ");
    }
}

/// <summary>Proves resolution ignores <see cref="Environment.CurrentDirectory"/> (global state, so serialized).</summary>
[Collection(CurrentDirectoryTestCollection.Name)]
public sealed class DatabasePathResolverCurrentDirectoryTests : IDisposable
{
    private readonly TempConfigDirectory _baseDir = new();
    private readonly TempConfigDirectory _otherDir = new();

    public void Dispose()
    {
        _baseDir.Dispose();
        _otherDir.Dispose();
    }

    [Fact]
    public void Load_ResolvesRelativePathAgainstBaseDirectory_NotCurrentDirectory()
    {
        _baseDir.WriteBase("""{ "Database": { "ClementineDbPath": "c.db", "OutputDbPath": "o.db" } }""");
        var original = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = _otherDir.Path;

            var config = LayeredJsonConfigurationLoader.Load(_baseDir.Path).Configuration;

            config["Database:ClementineDbPath"].Should().Be(Path.Combine(_baseDir.Path, "c.db"));
            config["Database:OutputDbPath"].Should().Be(Path.Combine(_baseDir.Path, "o.db"));
        }
        finally
        {
            Environment.CurrentDirectory = original;
        }
    }
}
