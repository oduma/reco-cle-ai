using System.Collections.Frozen;
using System.Text.Json;
using ConCal.Observability;

namespace ConCal.Llm.Transport;

/// <summary>
/// Extracts only the safe parts of a Google API error envelope (<c>{"error":{"status":..,"message":..}}</c>):
/// an allowlisted <c>google.rpc.Code</c> status and a key-redacted, terminal-sanitized, length-bounded message.
/// Non-JSON, oversized, malformed or wrong-shaped bodies yield nothing, and no other field is ever read.
/// </summary>
internal static class GoogleApiErrorReader
{
    /// <summary>Largest error body (bytes declared, characters read) that is inspected.</summary>
    public const int MaxBodyLength = 16_384;

    /// <summary>Largest provider message kept, ellipsis included.</summary>
    public const int MaxMessageLength = 200;

    private const string Redacted = "[REDACTED]";

    private static readonly FrozenSet<string> CanonicalStatuses = FrozenSet.ToFrozenSet(
    [
        "CANCELLED", "UNKNOWN", "INVALID_ARGUMENT", "DEADLINE_EXCEEDED", "NOT_FOUND", "ALREADY_EXISTS",
        "PERMISSION_DENIED", "RESOURCE_EXHAUSTED", "FAILED_PRECONDITION", "ABORTED", "OUT_OF_RANGE",
        "UNIMPLEMENTED", "INTERNAL", "UNAVAILABLE", "DATA_LOSS", "UNAUTHENTICATED",
    ], StringComparer.Ordinal);

    /// <summary>
    /// Reads <paramref name="content"/> (buffered, so it stays readable by the SDK) when it is a JSON body of at most
    /// <see cref="MaxBodyLength"/>, and returns its safe status and message.
    /// </summary>
    public static async Task<(string? Status, string? Message)> ReadAsync(
        HttpContent content, string? apiKey, CancellationToken cancellationToken)
    {
        if (!IsJson(content.Headers.ContentType?.MediaType) || content.Headers.ContentLength > MaxBodyLength)
        {
            return (null, null);
        }

        var body = await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return body.Length > MaxBodyLength ? (null, null) : Parse(body, apiKey);
    }

    private static bool IsJson(string? mediaType) =>
        string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase)
        || (mediaType?.EndsWith("+json", StringComparison.OrdinalIgnoreCase) ?? false);

    private static (string? Status, string? Message) Parse(string body, string? apiKey)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return (null, null);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("error", out var error)
                || error.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            return (ReadStatus(error), ReadMessage(error, apiKey));
        }
    }

    private static string? ReadStatus(JsonElement error) =>
        ReadString(error, "status") is { } status && CanonicalStatuses.Contains(status) ? status : null;

    private static string? ReadMessage(JsonElement error, string? apiKey)
    {
        if (ReadString(error, "message") is not { } message)
        {
            return null;
        }

        // Redact before truncating so no key prefix can survive at the truncation boundary.
        var redacted = string.IsNullOrEmpty(apiKey) ? message : message.Replace(apiKey, Redacted, StringComparison.Ordinal);
        var trimmed = ConsoleTextSanitizer.Sanitize(redacted).Trim();
        return trimmed.Length == 0 ? null : ConsoleTextSanitizer.Sanitize(trimmed, MaxMessageLength);
    }

    private static string? ReadString(JsonElement error, string name) =>
        error.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
