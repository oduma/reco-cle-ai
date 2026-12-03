namespace ConCal.Tests.Architecture;

/// <summary>A forbidden token found in a source file, with the path relative to the scanned root.</summary>
internal sealed record SourceViolation(string RelativePath, string Token);

/// <summary>Plain ordinal text scanning of C# sources for forbidden tokens (no regex by design).</summary>
internal static class SourceScanner
{
    private static readonly string[] ExcludedFolderNames = ["bin", "obj"];

    /// <summary>Returns the tokens (in the given order) that occur in <paramref name="source"/>, case-sensitively.</summary>
    public static IReadOnlyList<string> FindTokens(string source, IEnumerable<string> tokens) =>
        tokens.Where(t => source.Contains(t, StringComparison.Ordinal)).ToList();

    /// <summary>
    /// Enumerates <c>*.cs</c> files under <paramref name="rootDirectory"/> recursively, skipping any file whose
    /// relative path passes through a <c>bin</c> or <c>obj</c> folder. A missing directory yields nothing.
    /// </summary>
    public static IReadOnlyList<string> EnumerateSourceFiles(string rootDirectory)
    {
        if (!Directory.Exists(rootDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(rootDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsInExcludedFolder(rootDirectory, file))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Scans every source file under <paramref name="rootDirectory"/> and reports each file/token hit. Paths are
    /// reported relative to <paramref name="reportRelativeTo"/> (defaults to <paramref name="rootDirectory"/>).
    /// </summary>
    public static IReadOnlyList<SourceViolation> ScanDirectory(
        string rootDirectory, IReadOnlyCollection<string> tokens, string? reportRelativeTo = null) =>
        EnumerateSourceFiles(rootDirectory)
            .SelectMany(file => FindTokens(File.ReadAllText(file), tokens)
                .Select(token => new SourceViolation(Path.GetRelativePath(reportRelativeTo ?? rootDirectory, file), token)))
            .ToList();

    /// <summary>Formats violations as actionable "file: 'token'" lines.</summary>
    public static string Describe(IReadOnlyCollection<SourceViolation> violations) =>
        violations.Count == 0
            ? "(none)"
            : string.Join(Environment.NewLine, violations.Select(v => $"{v.RelativePath}: '{v.Token}'"));

    private static bool IsInExcludedFolder(string rootDirectory, string file)
    {
        var relativeDirectory = Path.GetDirectoryName(Path.GetRelativePath(rootDirectory, file)) ?? string.Empty;
        var segments = relativeDirectory.Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);

        return segments.Any(s => ExcludedFolderNames.Contains(s, StringComparer.OrdinalIgnoreCase));
    }
}
