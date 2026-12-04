using System.Text;

namespace ConCal.Observability;

/// <summary>
/// Neutralises untrusted text (LLM output, filenames, tags) before it reaches a terminal: strips ANSI
/// CSI/OSC escape sequences, C0/C1 controls and BiDi overrides in a single forward scan, and keeps
/// every other character (including surrogate pairs) verbatim.
/// </summary>
internal static class ConsoleTextSanitizer
{
    private const char Esc = '\u001b';
    private const char Bel = '\u0007';
    private const string Ellipsis = "...";

    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        var i = 0;
        while (i < value.Length)
        {
            var c = value[i];
            if (c == Esc)
            {
                i = SkipEscapeSequence(value, i);
                continue;
            }

            if (c is '\r' or '\n' or '\t')
            {
                builder.Append(' ');
            }
            else if (!IsDropped(c))
            {
                builder.Append(c);
            }

            i++;
        }

        return builder.ToString();
    }

    public static string Sanitize(string? value, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLength);

        var sanitized = Sanitize(value);
        if (sanitized.Length <= maxLength)
        {
            return sanitized;
        }

        if (maxLength <= Ellipsis.Length)
        {
            return Ellipsis[..maxLength];
        }

        var cut = maxLength - Ellipsis.Length;
        if (char.IsHighSurrogate(sanitized[cut - 1]) && char.IsLowSurrogate(sanitized[cut]))
        {
            cut--;
        }

        return string.Concat(sanitized.AsSpan(0, cut), Ellipsis);
    }

    public static string JoinForLog(IEnumerable<string> values, int maxItems, int maxItemLength)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxItemLength);

        List<string> parts = [];
        var count = 0;
        foreach (var value in values)
        {
            if (count < maxItems)
            {
                parts.Add(Sanitize(value, maxItemLength));
            }

            count++;
        }

        if (count > maxItems)
        {
            parts.Add($"... (+{count - maxItems} more)");
        }

        return string.Join(", ", parts);
    }

    /// <summary>Returns the index just past the escape sequence starting at <paramref name="escIndex"/>.</summary>
    private static int SkipEscapeSequence(string value, int escIndex)
    {
        var next = escIndex + 1;
        if (next >= value.Length)
        {
            return value.Length;
        }

        return value[next] switch
        {
            '[' => SkipControlSequence(value, next + 1),
            ']' => SkipOperatingSystemCommand(value, next + 1),
            _ => next,
        };
    }

    /// <summary>CSI: skip through the first final byte (0x40..0x7E); an unterminated sequence drops the rest.</summary>
    private static int SkipControlSequence(string value, int start)
    {
        for (var i = start; i < value.Length; i++)
        {
            if (value[i] is >= '\u0040' and <= '\u007e')
            {
                return i + 1;
            }
        }

        return value.Length;
    }

    /// <summary>OSC: skip through BEL or ESC-backslash; an unterminated sequence drops the rest.</summary>
    private static int SkipOperatingSystemCommand(string value, int start)
    {
        for (var i = start; i < value.Length; i++)
        {
            if (value[i] == Bel)
            {
                return i + 1;
            }

            if (value[i] == Esc && i + 1 < value.Length && value[i + 1] == '\\')
            {
                return i + 2;
            }
        }

        return value.Length;
    }

    private static bool IsDropped(char c) =>
        c is <= '\u001f' or (>= '\u007f' and <= '\u009f')
            or '\u061c' or '\u200e' or '\u200f'
            or (>= '\u202a' and <= '\u202e')
            or (>= '\u2066' and <= '\u2069');
}
