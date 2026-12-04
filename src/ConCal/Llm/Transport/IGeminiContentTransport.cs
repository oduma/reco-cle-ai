using Google.GenAI.Types;

namespace ConCal.Llm.Transport;

/// <summary>Narrow seam over the Gemini <c>generateContent</c> call. Returns the raw response text.</summary>
internal interface IGeminiContentTransport
{
    /// <summary>Sends <paramref name="userPayloadJson"/> to <paramref name="model"/> and returns the raw response text.</summary>
    /// <exception cref="GeminiTransportException">The request failed with or without an HTTP status.</exception>
    Task<string?> GenerateAsync(
        string model, string userPayloadJson, GenerateContentConfig config, CancellationToken cancellationToken);
}
