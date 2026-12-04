using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ConCal.Observability;
using Microsoft.Extensions.Configuration;

namespace ConCal.Pipeline.Startup;

/// <summary>The built configuration plus the file names that contributed to it, in load order.</summary>
internal sealed record LoadedConfiguration(IConfigurationRoot Configuration, IReadOnlyList<string> LoadedFiles);

/// <summary>
/// Loads <c>appsettings.json</c> (required) and <c>appsettings.Local.json</c> (optional) from the executable directory,
/// merging at the JSON-object level so arrays and scalars are replaced whole rather than merged by index.
/// </summary>
internal static class LayeredJsonConfigurationLoader
{
    public const string BaseFileName = "appsettings.json";
    public const string LocalFileName = "appsettings.Local.json";

    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static LoadedConfiguration Load(string baseDirectory) => Load(baseDirectory, File.ReadAllText);

    /// <summary>Test seam: <paramref name="readAllText"/> replaces <see cref="File.ReadAllText(string)"/>.</summary>
    internal static LoadedConfiguration Load(string baseDirectory, Func<string, string> readAllText)
    {
        var basePath = Path.Combine(baseDirectory, BaseFileName);
        if (!File.Exists(basePath))
        {
            throw new ConfigurationLoadException(
                $"{BaseFileName} was not found next to the ConCal executable ({ConsoleTextSanitizer.Sanitize(baseDirectory)}).");
        }

        var root = ReadObject(basePath, BaseFileName, readAllText);
        List<string> loadedFiles = [BaseFileName];

        var localPath = Path.Combine(baseDirectory, LocalFileName);
        if (File.Exists(localPath))
        {
            MergeInto(root, ReadObject(localPath, LocalFileName, readAllText));
            loadedFiles.Add(LocalFileName);
        }

        DatabasePathResolver.Resolve(root, baseDirectory);

        var bytes = Encoding.UTF8.GetBytes(root.ToJsonString());
        var configuration = new ConfigurationBuilder().AddJsonStream(new MemoryStream(bytes)).Build();
        return new LoadedConfiguration(configuration, loadedFiles);
    }

    /// <summary>
    /// Merges <paramref name="overlay"/> into <paramref name="target"/>: objects recurse; anything else (arrays,
    /// scalars, <c>null</c>, type mismatches) replaces the target value with a clone. Replaced keys keep the target's casing.
    /// </summary>
    internal static void MergeInto(JsonObject target, JsonObject overlay)
    {
        foreach (var (name, value) in overlay)
        {
            var index = target.IndexOfIgnoreCase(name);
            if (index < 0)
            {
                target.Add(name, value?.DeepClone());
            }
            else if (target.GetAt(index).Value is JsonObject targetChild && value is JsonObject overlayChild)
            {
                MergeInto(targetChild, overlayChild);
            }
            else
            {
                target.SetAt(index, value?.DeepClone());
            }
        }
    }

    private static JsonObject ReadObject(string path, string fileName, Func<string, string> readAllText)
    {
        string text;
        try
        {
            text = readAllText(path);
        }
        catch (IOException)
        {
            throw Unreadable(fileName);
        }
        catch (UnauthorizedAccessException)
        {
            throw Unreadable(fileName);
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(text, NodeOptions, DocumentOptions);
        }
        catch (JsonException ex)
        {
            throw new ConfigurationLoadException(
                $"{fileName} is not valid JSON (line {ex.LineNumber.GetValueOrDefault() + 1}, position {ex.BytePositionInLine.GetValueOrDefault() + 1}).");
        }

        if (node is not JsonObject root)
        {
            throw new ConfigurationLoadException($"{fileName} must contain a JSON object at its root.");
        }

        try
        {
            Materialize(root);
        }
        catch (ArgumentException)
        {
            throw new ConfigurationLoadException($"{fileName} contains duplicate property names.");
        }

        return root;
    }

    private static ConfigurationLoadException Unreadable(string fileName) => new($"{fileName} could not be read.");

    /// <summary>
    /// Parsed nodes are built lazily; enumerating every object and array forces it now, so duplicate property
    /// names (case-insensitive) surface here, attributable to this file, rather than later during the merge.
    /// </summary>
    private static void Materialize(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (_, child) in obj)
                {
                    Materialize(child);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    Materialize(child);
                }

                break;
        }
    }
}
