namespace ConCal.Configuration;

/// <summary>Selects the file-path string comparison for an OS (case-insensitive on Windows, ordinal elsewhere).</summary>
internal static class PathComparison
{
    public static StringComparison For(bool isWindows)
        => isWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
