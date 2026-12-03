using System.Globalization;
using System.Text;
using ConCal.Configuration;

namespace ConCal.Domain;

/// <summary>
/// Parses Clementine song paths (Epic #94 FR-6): strips the <c>file://</c> scheme, percent-decodes
/// tolerantly as UTF-8, normalises separators to <c>/</c>, extracts the parent directory and
/// detects collections by directory-only token containment.
/// </summary>
public static class SongPathParser
{
    private const string FileScheme = "file://";

    // Invalid byte sequences decode to U+FFFD instead of throwing.
    private static readonly UTF8Encoding TolerantUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    public static ParsedSongPath Parse(string? rawFilename, CollectionsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var raw = rawFilename ?? string.Empty;
        var normalized = PercentDecode(StripScheme(raw)).Replace('\\', '/');
        var directory = ExtractDirectory(normalized);

        return new ParsedSongPath(raw, directory, IsCollection(directory, options));
    }

    /// <summary>Removes a leading <c>file://</c> and, for Windows URIs, the slash before the drive letter.</summary>
    private static string StripScheme(string path)
    {
        if (!path.StartsWith(FileScheme, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        var stripped = path[FileScheme.Length..];
        var isSlashedDrive = stripped.Length >= 3
            && stripped[0] == '/'
            && char.IsAsciiLetter(stripped[1])
            && stripped[2] == ':';

        return isSlashedDrive ? stripped[1..] : stripped;
    }

    /// <summary>
    /// Decodes <c>%XX</c> escapes into raw bytes and re-encodes every literal run (including a
    /// malformed <c>%</c> and whole surrogate pairs) as UTF-8, then decodes the buffer tolerantly.
    /// <c>+</c> is left untouched.
    /// </summary>
    private static string PercentDecode(string path)
    {
        var buffer = new byte[Encoding.UTF8.GetMaxByteCount(path.Length)];
        var length = 0;
        var literalStart = 0;
        var i = 0;

        while (i < path.Length)
        {
            if (!IsEscapeAt(path, i))
            {
                i++;
                continue;
            }

            length += Encoding.UTF8.GetBytes(path.AsSpan(literalStart, i - literalStart), buffer.AsSpan(length));
            buffer[length++] = byte.Parse(path.AsSpan(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            i += 3;
            literalStart = i;
        }

        length += Encoding.UTF8.GetBytes(path.AsSpan(literalStart), buffer.AsSpan(length));

        return TolerantUtf8.GetString(buffer, 0, length);
    }

    private static bool IsEscapeAt(string path, int index) =>
        index + 2 < path.Length
        && path[index] == '%'
        && char.IsAsciiHexDigit(path[index + 1])
        && char.IsAsciiHexDigit(path[index + 2]);

    /// <summary>Everything before the last <c>/</c>; empty when there is none or it is the root slash.</summary>
    private static string ExtractDirectory(string path)
    {
        var lastSlash = path.LastIndexOf('/');

        return lastSlash <= 0 ? string.Empty : path[..lastSlash];
    }

    /// <summary>True when any non-blank token (matched as-is) occurs in the directory.</summary>
    private static bool IsCollection(string directory, CollectionsOptions options)
    {
        if (directory.Length == 0)
        {
            return false;
        }

        var comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var tokens = options.PathMatchTokens ?? [];

        return tokens.Any(token => !string.IsNullOrWhiteSpace(token) && directory.Contains(token, comparison));
    }
}
