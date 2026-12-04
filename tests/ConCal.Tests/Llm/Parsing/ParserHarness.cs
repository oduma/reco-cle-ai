using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>
/// Dispatches to the typed <see cref="LlmResponseParser"/> entry points and normalizes their results to
/// <c>(Id, Fields[])</c> where <c>Fields</c> follows the order of <see cref="FieldsOf"/>.
/// </summary>
internal static class ParserHarness
{
    internal static readonly ParserOperation[] AllOperations =
        [ParserOperation.Credits, ParserOperation.Albums, ParserOperation.Titles];

    internal static string[] FieldsOf(ParserOperation operation) => operation switch
    {
        ParserOperation.Credits => ["primary_artists", "featured_artists"],
        ParserOperation.Albums => ["curators"],
        ParserOperation.Titles => ["featured_artists", "remixers"],
        _ => throw new ArgumentOutOfRangeException(nameof(operation)),
    };

    internal static IReadOnlyList<NormalizedItem> Parse(
        ParserOperation operation,
        string? text,
        IReadOnlyCollection<int> expectedIds) => operation switch
    {
        ParserOperation.Credits => LlmResponseParser.ParseCredits(text, expectedIds)
            .Select(r => new NormalizedItem(r.Id, [r.PrimaryArtists, r.FeaturedArtists])).ToList(),
        ParserOperation.Albums => LlmResponseParser.ParseAlbums(text, expectedIds)
            .Select(r => new NormalizedItem(r.Id, [r.Curators])).ToList(),
        ParserOperation.Titles => LlmResponseParser.ParseTitles(text, expectedIds)
            .Select(r => new NormalizedItem(r.Id, [r.FeaturedArtists, r.Remixers])).ToList(),
        _ => throw new ArgumentOutOfRangeException(nameof(operation)),
    };

    /// <summary>
    /// Builds one item object with raw JSON for the id (<see langword="null"/> omits it) and every required field set
    /// to <c>[]</c>, unless overridden. An override of <see langword="null"/> omits that field.
    /// </summary>
    internal static string Item(
        ParserOperation operation,
        string? idJson,
        IReadOnlyDictionary<string, string?>? fieldOverrides = null,
        string? extraProperties = null)
    {
        var parts = new List<string>();
        if (idJson is not null)
        {
            parts.Add($"\"id\":{idJson}");
        }

        foreach (var field in FieldsOf(operation))
        {
            var value = "[]";
            if (fieldOverrides is not null && fieldOverrides.TryGetValue(field, out var overrideValue))
            {
                if (overrideValue is null)
                {
                    continue;
                }

                value = overrideValue;
            }

            parts.Add($"\"{field}\":{value}");
        }

        if (extraProperties is not null)
        {
            parts.Add(extraProperties);
        }

        return "{" + string.Join(",", parts) + "}";
    }

    internal static string Envelope(params string[] items) => "{\"items\":[" + string.Join(",", items) + "]}";

    /// <summary>A valid envelope containing one empty-field item for each id, in the given order.</summary>
    internal static string ValidEnvelope(ParserOperation operation, params int[] ids)
        => Envelope(ids.Select(id => Item(operation, id.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToArray());

    internal static Action Invoking(ParserOperation operation, string? text, IReadOnlyCollection<int> expectedIds)
        => () => Parse(operation, text, expectedIds);
}

/// <summary>An operation-independent view of one parsed result item.</summary>
internal sealed record NormalizedItem(int Id, IReadOnlyList<string>[] Fields);
