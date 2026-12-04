using System.Text.Json.Nodes;

namespace ConCal.Pipeline.Startup;

/// <summary>Makes relative database paths absolute against the executable directory, never the working directory.</summary>
internal static class DatabasePathResolver
{
    private static readonly string[] PathKeys = ["ClementineDbPath", "OutputDbPath"];

    public static void Resolve(JsonObject root, string baseDirectory)
    {
        var sectionIndex = root.IndexOfIgnoreCase("Database");
        if (sectionIndex < 0 || root.GetAt(sectionIndex).Value is not JsonObject database)
        {
            return;
        }

        foreach (var key in PathKeys)
        {
            ResolveKey(database, key, baseDirectory);
        }
    }

    private static void ResolveKey(JsonObject database, string key, string baseDirectory)
    {
        var index = database.IndexOfIgnoreCase(key);
        if (index < 0
            || database.GetAt(index).Value is not JsonValue value
            || !value.TryGetValue<string>(out var raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return;
        }

        var trimmed = raw.Trim();
        try
        {
            // Not IsPathRooted: on Windows "C:x.db" and "\x.db" are rooted yet resolved against the working directory.
            var resolved = Path.IsPathFullyQualified(trimmed) ? trimmed : Path.GetFullPath(trimmed, baseDirectory);
            database.SetAt(index, JsonValue.Create(resolved));
        }
        catch (ArgumentException)
        {
            // Leave the raw value so ConCalOptionsValidator reports its standard "is not a valid file path" error.
        }
    }
}
