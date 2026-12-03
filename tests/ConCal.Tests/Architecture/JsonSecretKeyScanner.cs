using System.Text.Json;

namespace ConCal.Tests.Architecture;

/// <summary>Walks a JSON document recursively and reports property names that look secret-bearing.</summary>
internal static class JsonSecretKeyScanner
{
    /// <summary>
    /// Returns the colon-separated paths (configuration-style, array indices included) of every property whose
    /// name equals or contains any of <paramref name="forbiddenFragments"/>, compared case-insensitively.
    /// </summary>
    public static IReadOnlyList<string> FindForbiddenProperties(JsonElement root, IReadOnlyCollection<string> forbiddenFragments) =>
        EnumerateProperties(root, prefix: null)
            .Where(p => forbiddenFragments.Any(f => p.Name.Contains(f, StringComparison.OrdinalIgnoreCase)))
            .Select(p => p.Path)
            .ToList();

    /// <summary>Returns the colon-separated path of every property in the document, in document order.</summary>
    public static IReadOnlyList<string> EnumeratePropertyPaths(JsonElement root) =>
        EnumerateProperties(root, prefix: null).Select(p => p.Path).ToList();

    private static IEnumerable<(string Name, string Path)> EnumerateProperties(JsonElement element, string? prefix)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    var path = Combine(prefix, property.Name);
                    yield return (property.Name, path);

                    foreach (var nested in EnumerateProperties(property.Value, path))
                    {
                        yield return nested;
                    }
                }

                break;

            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                {
                    foreach (var nested in EnumerateProperties(item, Combine(prefix, index.ToString())))
                    {
                        yield return nested;
                    }

                    index++;
                }

                break;
        }
    }

    private static string Combine(string? prefix, string segment) =>
        prefix is null ? segment : $"{prefix}:{segment}";
}
