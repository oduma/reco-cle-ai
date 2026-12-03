using System.Text.Json;
using ConCal.Abstractions;

namespace ConCal.Llm.Prompts;

/// <summary>Serializes validated batches into the JSON user payloads (Epic #96 FR-2.1, FR-3.1, FR-4.1).</summary>
internal static class LlmRequestPayloads
{
    public static string Credits(IReadOnlyList<CreditBatchItem> batch)
        => Write("credits", batch, static (writer, item) =>
        {
            writer.WriteNumber("id", item.Id);
            writer.WriteString("credit", item.RawCredit);
        });

    public static string Albums(IReadOnlyList<AlbumBatchItem> batch)
        => Write("albums", batch, static (writer, item) =>
        {
            writer.WriteNumber("id", item.Id);
            writer.WriteString("album", item.RawAlbum);
        });

    public static string Tracks(IReadOnlyList<TitleBatchItem> batch)
        => Write("tracks", batch, static (writer, item) =>
        {
            writer.WriteNumber("id", item.Id);
            writer.WriteStartArray("main_artists");
            foreach (var artist in item.MainArtists)
            {
                writer.WriteStringValue(artist);
            }

            writer.WriteEndArray();
            writer.WriteString("title", item.Title);
        });

    private static string Write<T>(string rootKey, IReadOnlyList<T> batch, Action<Utf8JsonWriter, T> writeItemProperties)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteStartArray(rootKey);
            foreach (var item in batch)
            {
                writer.WriteStartObject();
                writeItemProperties(writer, item);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }
}
