using System.Text.Json;
using ConCal.Abstractions;
using ConCal.Llm.Prompts;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>Issue #118 / Epic #96 FR-2.1, FR-3.1, FR-4.1: batched JSON user payloads (asserted by parsing back).</summary>
public class LlmRequestPayloadsTests
{
    private const string Padded = "  Florence and the Machine \t";
    private const string NonAscii = "Beyoncé & Motörhead — Sigur Rós \U0001F3B5 東京";
    private const string Tricky = "\"quoted\" <tag> \\ back/slash 'apos' +plus";

    [Fact]
    public void Type_IsInternalStatic()
    {
        var type = typeof(LlmRequestPayloads);

        type.IsPublic.Should().BeFalse();
        type.IsAbstract.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
    }

    private static JsonElement ParseRootArray(string json, string rootKey)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement.Clone();

        root.ValueKind.Should().Be(JsonValueKind.Object);
        root.EnumerateObject().Select(p => p.Name).Should().Equal(rootKey);
        var array = root.GetProperty(rootKey);
        array.ValueKind.Should().Be(JsonValueKind.Array);
        return array;
    }

    private static void ShouldHavePropertyNames(JsonElement item, params string[] names)
        => item.EnumerateObject().Select(p => p.Name).Should().Equal(names);

    // ------------------------------------------------------------------ credits

    [Fact]
    public void Credits_HasExactShape_OrderAndRawValues()
    {
        IReadOnlyList<CreditBatchItem> batch =
        [
            new(7, Padded),
            new(-3, NonAscii),
            new(int.MaxValue, Tricky),
            new(0, ""),
        ];

        var credits = ParseRootArray(LlmRequestPayloads.Credits(batch), "credits");

        credits.GetArrayLength().Should().Be(4);
        var items = credits.EnumerateArray().ToArray();
        for (var i = 0; i < batch.Count; i++)
        {
            ShouldHavePropertyNames(items[i], "id", "credit");
            items[i].GetProperty("id").ValueKind.Should().Be(JsonValueKind.Number);
            items[i].GetProperty("id").GetInt32().Should().Be(batch[i].Id);
            items[i].GetProperty("credit").GetString().Should().Be(batch[i].RawCredit);
        }
    }

    [Fact]
    public void Credits_EmptyBatch_SerializesEmptyArray()
        => ParseRootArray(LlmRequestPayloads.Credits([]), "credits").GetArrayLength().Should().Be(0);

    [Fact]
    public void Credits_MatchesEpicExample()
    {
        var json = LlmRequestPayloads.Credits(
        [
            new(1, "Florence and the Machine"),
            new(2, "Gorillaz feat. De La Soul & Bootie Brown"),
        ]);

        var credits = ParseRootArray(json, "credits").EnumerateArray().ToArray();
        credits[0].GetProperty("credit").GetString().Should().Be("Florence and the Machine");
        credits[1].GetProperty("credit").GetString().Should().Be("Gorillaz feat. De La Soul & Bootie Brown");
    }

    // ------------------------------------------------------------------ albums

    [Fact]
    public void Albums_HasExactShape_OrderAndRawValues()
    {
        IReadOnlyList<AlbumBatchItem> batch =
        [
            new(2, "Late Night Tales: Jon Hopkins"),
            new(1, Padded),
            new(9, NonAscii),
            new(4, Tricky),
            new(5, ""),
        ];

        var albums = ParseRootArray(LlmRequestPayloads.Albums(batch), "albums");

        albums.GetArrayLength().Should().Be(5);
        var items = albums.EnumerateArray().ToArray();
        for (var i = 0; i < batch.Count; i++)
        {
            ShouldHavePropertyNames(items[i], "id", "album");
            items[i].GetProperty("id").GetInt32().Should().Be(batch[i].Id);
            items[i].GetProperty("album").GetString().Should().Be(batch[i].RawAlbum);
        }
    }

    [Fact]
    public void Albums_EmptyBatch_SerializesEmptyArray()
        => ParseRootArray(LlmRequestPayloads.Albums([]), "albums").GetArrayLength().Should().Be(0);

    // ------------------------------------------------------------------ tracks

    [Fact]
    public void Tracks_HasExactShape_OrderAndRawValues()
    {
        IReadOnlyList<TitleBatchItem> batch =
        [
            new(1, ["Bonobo"], "Cirrus (DJ Koze Remix)"),
            new(2, ["The Notwist", Padded, NonAscii], Tricky),
            new(3, [], "Teardrop"),
            new(4, ["", " "], ""),
            new(5, ["Zed", "Alpha", "Mid"], NonAscii),
        ];

        var tracks = ParseRootArray(LlmRequestPayloads.Tracks(batch), "tracks");

        tracks.GetArrayLength().Should().Be(5);
        var items = tracks.EnumerateArray().ToArray();
        for (var i = 0; i < batch.Count; i++)
        {
            ShouldHavePropertyNames(items[i], "id", "main_artists", "title");
            items[i].GetProperty("id").GetInt32().Should().Be(batch[i].Id);
            var mainArtists = items[i].GetProperty("main_artists");
            mainArtists.ValueKind.Should().Be(JsonValueKind.Array);
            mainArtists.EnumerateArray().Select(e => e.GetString()).Should().Equal(batch[i].MainArtists);
            items[i].GetProperty("title").GetString().Should().Be(batch[i].Title);
        }
    }

    [Fact]
    public void Tracks_EmptyMainArtists_SerializesEmptyArray()
    {
        var json = LlmRequestPayloads.Tracks([new(1, [], "Teardrop")]);

        var mainArtists = ParseRootArray(json, "tracks")[0].GetProperty("main_artists");
        mainArtists.ValueKind.Should().Be(JsonValueKind.Array);
        mainArtists.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public void Tracks_EmptyBatch_SerializesEmptyArray()
        => ParseRootArray(LlmRequestPayloads.Tracks([]), "tracks").GetArrayLength().Should().Be(0);
}
