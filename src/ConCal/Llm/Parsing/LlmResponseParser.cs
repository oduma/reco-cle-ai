using System.Text.Json;
using ConCal.Abstractions;

namespace ConCal.Llm.Parsing;

/// <summary>
/// Strict structural and id-correspondence validation of raw LLM responses (Epic #96 FR-6). Every failure is an
/// <see cref="LlmResponseValidationException"/> whose message is a fixed safe category; response text, artist
/// strings and id values are never echoed. Extra unknown properties are ignored (the schema is enforced
/// server-side). Results keep the response order.
/// </summary>
internal static class LlmResponseParser
{
    private static readonly string[] CreditFields = ["primary_artists", "featured_artists"];
    private static readonly string[] AlbumFields = ["curators"];
    private static readonly string[] TitleFields = ["featured_artists", "remixers"];

    public static IReadOnlyList<CreditBatchResultItem> ParseCredits(string? text, IReadOnlyCollection<int> expectedIds)
        => Parse(text, expectedIds, CreditFields, static (id, f) => new CreditBatchResultItem(id, f[0], f[1]));

    public static IReadOnlyList<AlbumBatchResultItem> ParseAlbums(string? text, IReadOnlyCollection<int> expectedIds)
        => Parse(text, expectedIds, AlbumFields, static (id, f) => new AlbumBatchResultItem(id, f[0]));

    public static IReadOnlyList<TitleBatchResultItem> ParseTitles(string? text, IReadOnlyCollection<int> expectedIds)
        => Parse(text, expectedIds, TitleFields, static (id, f) => new TitleBatchResultItem(id, f[0], f[1]));

    private static List<TResult> Parse<TResult>(
        string? text,
        IReadOnlyCollection<int> expectedIds,
        string[] arrayFields,
        Func<int, IReadOnlyList<string>[], TResult> map)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new LlmResponseValidationException("empty response");
        }

        using var document = ParseDocument(text);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new LlmResponseValidationException("root is not an object");
        }

        if (!root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
        {
            throw new LlmResponseValidationException("items missing or not an array");
        }

        HashSet<int> expected = [.. expectedIds];
        HashSet<int> seen = [];
        var results = new List<TResult>(items.GetArrayLength());

        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new LlmResponseValidationException("item is not an object");
            }

            var id = ReadId(item);
            var fields = new IReadOnlyList<string>[arrayFields.Length];
            for (var i = 0; i < arrayFields.Length; i++)
            {
                fields[i] = ReadStringArray(item, arrayFields[i]);
            }

            if (!expected.Contains(id))
            {
                throw new LlmResponseValidationException("unknown id");
            }

            if (!seen.Add(id))
            {
                throw new LlmResponseValidationException("duplicate id");
            }

            results.Add(map(id, fields));
        }

        // Every seen id is a member of the expected set, so a count mismatch means at least one id was omitted.
        if (seen.Count != expected.Count)
        {
            throw new LlmResponseValidationException("missing id");
        }

        return results;
    }

    private static JsonDocument ParseDocument(string text)
    {
        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            // The JsonException is deliberately dropped: its message echoes response content.
            throw new LlmResponseValidationException("invalid JSON");
        }
    }

    private static int ReadId(JsonElement item)
    {
        if (!item.TryGetProperty("id", out var idElement)
            || idElement.ValueKind != JsonValueKind.Number
            || !idElement.TryGetInt32(out var id))
        {
            throw new LlmResponseValidationException("id missing or not a 32-bit integer");
        }

        return id;
    }

    private static List<string> ReadStringArray(JsonElement item, string field)
    {
        if (!item.TryGetProperty(field, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            throw new LlmResponseValidationException($"{field} missing or not an array");
        }

        var values = new List<string>(array.GetArrayLength());
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                throw new LlmResponseValidationException($"{field} contains a non-string element");
            }

            var value = element.GetString()!.Trim();
            if (value.Length > 0)
            {
                values.Add(value);
            }
        }

        return values;
    }
}
