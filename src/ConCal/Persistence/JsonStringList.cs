using System.Text.Encodings.Web;
using System.Text.Json;

namespace ConCal.Persistence;

/// <summary>
/// Converts artist-name lists to and from the JSON array text stored in the cache tables. Unicode is written
/// unescaped so stored values stay readable. Unreadable stored JSON throws <see cref="InvalidOperationException"/>
/// (a corrupt-cache signal) rather than silently yielding an empty list.
/// </summary>
internal static class JsonStringList
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Serialize(IReadOnlyList<string> values) =>
        JsonSerializer.Serialize(values, SerializerOptions);

    public static IReadOnlyList<string> Deserialize(string json)
    {
        string?[]? values;
        try
        {
            values = JsonSerializer.Deserialize<string?[]>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("A cached JSON string list is malformed.", ex);
        }

        if (values is null || Array.IndexOf(values, null) >= 0)
        {
            throw new InvalidOperationException("A cached JSON string list is null or contains a null element.");
        }

        return values!;
    }
}
