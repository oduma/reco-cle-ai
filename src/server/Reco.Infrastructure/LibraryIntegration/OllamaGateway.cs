using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Local Ollama ("Inner Voice") gateway (Epic #3 FR-4.2), ported from the legacy <c>OllamaGatewayService</c>.
/// Uses Ollama's OpenAI-compatible <c>/v1/chat/completions</c> endpoint; the default model is
/// <c>OLLAMA_WHISPER_MODEL</c>, and callers pass <c>OLLAMA_SHOUT_MODEL</c> explicitly.
/// The typed HttpClient gets a 5-minute timeout at registration because CPU inference is slow.
/// </summary>
internal sealed class OllamaGateway : LlmGatewayBase, IOllamaGateway
{
    internal const string Name = "Ollama";

    private const string SystemRole = "system";
    private const string AssistantRole = "assistant";

    private static readonly SettingKey BaseUrlKey = SettingKey.Create(AppSettingKeys.OllamaBaseUrl);
    private static readonly SettingKey WhisperModelKey = SettingKey.Create(AppSettingKeys.OllamaWhisperModel);
    private static readonly SettingKey DiaryInstructionKey = SettingKey.Create(AppSettingKeys.DiarySystemInstruction);

    private readonly HttpClient _httpClient;
    private readonly IAppSettingsReader _settings;

    public OllamaGateway(HttpClient httpClient, IAppSettingsReader settings, ILogger<OllamaGateway> logger)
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
        var url = await ResolveUrlAsync(cancellationToken);
        var resolvedModel = await ResolveModelAsync(model, cancellationToken);
        var requestBody = new
        {
            model = resolvedModel,
            messages = BuildMessages(systemInstruction, history, prompt),
            stream = false,
            response_format = new { type = "json_object" },
        };

        Logger.LogInformation(
            "[Ollama/Reco] → POST {Url} | model: {Model} | history: {H} turns | prompt: {L} chars",
            url, resolvedModel, history.Count, prompt.Length);

        return await ExecuteWithRetryAsync(
            ct => _httpClient.PostAsJsonAsync(url, requestBody, RequestJsonOptions, ct),
            async (response, ct) =>
            {
                var rawContent = ReadMessageContent(await ReadJsonAsync(response, ct)) ?? "{}";
                Logger.LogInformation("[Ollama/Reco] Response JSON: {L} chars", rawContent.Length);
                return ParseRecommendation(rawContent);
            },
            "Ollama/Reco",
            redactedSecret: null,
            cancellationToken);
    }

    public async Task<string> GenerateDiaryEntryAsync(
        string prompt,
        string? model = null,
        CancellationToken cancellationToken = default)
    {
        var url = await ResolveUrlAsync(cancellationToken);
        var resolvedModel = await ResolveModelAsync(model, cancellationToken);
        var systemInstruction = await _settings.GetStringAsync(
            DiaryInstructionKey, PromptDefaults.DiarySystemInstruction, cancellationToken);
        var requestBody = new
        {
            model = resolvedModel,
            messages = BuildMessages(systemInstruction, [], prompt),
            stream = false,
        };

        Logger.LogInformation(
            "[Ollama/Diary] → POST {Url} | model: {Model} | prompt: {L} chars", url, resolvedModel, prompt.Length);

        return await ExecuteWithRetryAsync(
            ct => _httpClient.PostAsJsonAsync(url, requestBody, RequestJsonOptions, ct),
            async (response, ct) =>
            {
                var text = ReadMessageContent(await ReadJsonAsync(response, ct)) ?? string.Empty;
                Logger.LogInformation("[Ollama/Diary] Response: {L} chars", text.Length);
                return text;
            },
            "Ollama/Diary",
            redactedSecret: null,
            cancellationToken);
    }

    /// <summary>System message (when given), then history with <c>model</c> mapped to <c>assistant</c>, then the prompt.</summary>
    private static List<ChatMessage> BuildMessages(
        string? systemInstruction, IReadOnlyList<ConversationMessage> history, string prompt)
    {
        var messages = new List<ChatMessage>(history.Count + 2);
        if (systemInstruction is not null)
        {
            messages.Add(new ChatMessage(SystemRole, systemInstruction));
        }

        foreach (var message in history)
        {
            var role = message.Role == ConversationMessage.ModelRole ? AssistantRole : message.Role;
            messages.Add(new ChatMessage(role, message.Content));
        }

        messages.Add(new ChatMessage(ConversationMessage.UserRole, prompt));
        return messages;
    }

    private static string? ReadMessageContent(JsonElement json) =>
        json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();

    private async Task<string> ResolveUrlAsync(CancellationToken cancellationToken)
    {
        var baseUrl = await _settings.GetStringAsync(
            BaseUrlKey, SettingDefaults.All[AppSettingKeys.OllamaBaseUrl], cancellationToken);
        return $"{baseUrl.TrimEnd('/')}/v1/chat/completions";
    }

    private async Task<string> ResolveModelAsync(string? model, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(model)
            ? await _settings.GetStringAsync(
                WhisperModelKey, SettingDefaults.All[AppSettingKeys.OllamaWhisperModel], cancellationToken)
            : model;

    /// <summary>One OpenAI-style chat message, serialized as <c>{ "role": ..., "content": ... }</c>.</summary>
    private sealed class ChatMessage(string role, string content)
    {
        public string Role { get; } = role;

        public string Content { get; } = content;
    }
}
