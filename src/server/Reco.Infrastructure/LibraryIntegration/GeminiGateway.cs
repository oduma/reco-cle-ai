using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Google Gemini ("Cosmic Voice") gateway (Epic #3 FR-4.2), ported from the legacy <c>GeminiGatewayService</c>.
/// Settings are read on every call, so Settings modal edits apply without a restart.
/// </summary>
/// <remarks>
/// Security: the API key travels only in the request URL. Logs use a sanitized URL (<c>key=***</c>), logged
/// error bodies have the key redacted, and exception messages never contain the URL.
/// </remarks>
internal sealed class GeminiGateway : LlmGatewayBase, IGeminiGateway
{
    internal const string Name = "Gemini";

    private static readonly SettingKey ApiKeyKey = SettingKey.Create(AppSettingKeys.GeminiApiKey);
    private static readonly SettingKey ModelKey = SettingKey.Create(AppSettingKeys.GeminiModel);
    private static readonly SettingKey BaseUrlKey = SettingKey.Create(AppSettingKeys.GeminiBaseUrl);
    private static readonly SettingKey DiaryInstructionKey = SettingKey.Create(AppSettingKeys.DiarySystemInstruction);

    /// <summary>Forces JSON output in the <c>{narrative, tracks}</c> shape (identical to the legacy schema).</summary>
    private static readonly object RecommendationGenerationConfig = new
    {
        responseMimeType = "application/json",
        responseSchema = new
        {
            type = "OBJECT",
            properties = new
            {
                narrative = new { type = "STRING" },
                tracks = new
                {
                    type = "ARRAY",
                    items = new
                    {
                        type = "OBJECT",
                        properties = new
                        {
                            title = new { type = "STRING" },
                            artist = new { type = "STRING" },
                            album = new { type = "STRING" },
                        },
                        required = new[] { "title", "artist" },
                    },
                },
            },
            required = new[] { "narrative", "tracks" },
        },
    };

    private readonly HttpClient _httpClient;
    private readonly IAppSettingsReader _settings;

    public GeminiGateway(HttpClient httpClient, IAppSettingsReader settings, ILogger<GeminiGateway> logger)
        : base(Name, logger)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    public async Task<LlmRecommendationResult> GetRecommendationAsync(
        string prompt,
        IReadOnlyList<ConversationMessage> history,
        string? systemInstruction = null,
        string? model = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await ResolveEndpointAsync(model, cancellationToken);
        var requestBody = new
        {
            systemInstruction = systemInstruction is null ? null : TextParts(systemInstruction),
            contents = history
                .Select(m => new { role = m.Role, parts = new[] { new { text = m.Content } } })
                .Append(new { role = ConversationMessage.UserRole, parts = new[] { new { text = prompt } } })
                .ToList(),
            generationConfig = RecommendationGenerationConfig,
        };

        Logger.LogInformation(
            "[Gemini/Reco] → POST {Url} | history: {H} turns | prompt: {L} chars",
            endpoint.SanitizedUrl, history.Count, prompt.Length);

        return await ExecuteWithRetryAsync(
            ct => _httpClient.PostAsJsonAsync(endpoint.Url, requestBody, RequestJsonOptions, ct),
            async (response, ct) =>
            {
                var rawText = ReadCandidateText(await ReadJsonAsync(response, ct)) ?? "{}";
                Logger.LogInformation("[Gemini/Reco] Response JSON: {L} chars", rawText.Length);
                return ParseRecommendation(rawText);
            },
            "Gemini/Reco",
            endpoint.ApiKey,
            cancellationToken);
    }

    /// <exception cref="InvalidOperationException">Gemini answered without diary text (the diary API maps this to 422).</exception>
    public async Task<string> GenerateDiaryEntryAsync(
        string prompt,
        string? model = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await ResolveEndpointAsync(model, cancellationToken);
        var systemInstruction = await _settings.GetStringAsync(
            DiaryInstructionKey, PromptDefaults.DiarySystemInstruction, cancellationToken);

        var requestBody = new
        {
            systemInstruction = TextParts(systemInstruction),
            contents = new[] { new { role = ConversationMessage.UserRole, parts = new[] { new { text = prompt } } } },
        };

        Logger.LogInformation("[Gemini/Diary] → POST {Url} | prompt: {L} chars", endpoint.SanitizedUrl, prompt.Length);

        return await ExecuteWithRetryAsync(
            ct => _httpClient.PostAsJsonAsync(endpoint.Url, requestBody, RequestJsonOptions, ct),
            async (response, ct) =>
            {
                var text = ReadCandidateText(await ReadJsonAsync(response, ct))
                    ?? throw new InvalidOperationException("Gemini returned empty diary text.");
                Logger.LogInformation("[Gemini/Diary] Response: {L} chars", text.Length);
                return text;
            },
            "Gemini/Diary",
            endpoint.ApiKey,
            cancellationToken);
    }

    private static object TextParts(string text) => new { parts = new[] { new { text } } };

    private static string? ReadCandidateText(JsonElement json) =>
        json.GetProperty("candidates")[0]
            .GetProperty("content").GetProperty("parts")[0]
            .GetProperty("text").GetString();

    private async Task<(string Url, string SanitizedUrl, string ApiKey)> ResolveEndpointAsync(string? model, CancellationToken cancellationToken)
    {
        var apiKey = await _settings.GetStringAsync(ApiKeyKey, string.Empty, cancellationToken);
        var resolvedModel = string.IsNullOrWhiteSpace(model)
            ? await _settings.GetStringAsync(ModelKey, SettingDefaults.All[AppSettingKeys.GeminiModel], cancellationToken)
            : model;
        var baseUrl = await _settings.GetStringAsync(BaseUrlKey, SettingDefaults.All[AppSettingKeys.GeminiBaseUrl], cancellationToken);

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Logger.LogWarning(
                "[Gemini] GEMINI_API_KEY is not configured; Gemini will reject the request. Set it in the settings panel.");
        }

        var path = $"{baseUrl.TrimEnd('/')}/v1beta/models/{Uri.EscapeDataString(resolvedModel)}:generateContent?key=";
        return (path + Uri.EscapeDataString(apiKey), path + "***", apiKey);
    }
}
