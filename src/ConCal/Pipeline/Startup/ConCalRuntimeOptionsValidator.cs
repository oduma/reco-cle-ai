using ConCal.Configuration;
using Microsoft.Extensions.Options;

namespace ConCal.Pipeline.Startup;

/// <summary>
/// Runtime safety bounds on top of <see cref="ConCalOptionsValidator"/>. Null options/sections and blank values are
/// left to the Phase 1 validator so each problem is reported exactly once (a blank model is checked by Phase 1 only).
/// </summary>
internal sealed class ConCalRuntimeOptionsValidator : IValidateOptions<ConCalOptions>
{
    public const int MaxModelLength = 128;
    public const int MaxRequestTimeoutSeconds = 600;
    public const int MaxRetries = 10;
    public const int MaxBackoffMs = 300_000;

    private const string LlmKey = LlmOptions.SectionName;
    private const string RetryKey = LlmOptions.SectionName + ":" + LlmRetryOptions.SectionName;

    public ValidateOptionsResult Validate(string? name, ConCalOptions options)
    {
        if (options?.Llm is not { } llm)
        {
            return ValidateOptionsResult.Skip;
        }

        List<string> errors = [];
        if (!string.IsNullOrWhiteSpace(llm.Model))
        {
            if (llm.Model.Length > MaxModelLength)
            {
                errors.Add($"{LlmKey}:{nameof(llm.Model)} must be at most {MaxModelLength} characters long.");
            }

            if (!IsLegalModel(llm.Model))
            {
                errors.Add($"{LlmKey}:{nameof(llm.Model)} may only contain ASCII letters, digits, '.', '_' and '-'.");
            }
        }

        RequireAtMost(errors, llm.RequestTimeoutSeconds, MaxRequestTimeoutSeconds, $"{LlmKey}:{nameof(llm.RequestTimeoutSeconds)}");
        if (llm.Retry is { } retry)
        {
            RequireAtMost(errors, retry.MaxRetries, MaxRetries, $"{RetryKey}:{nameof(retry.MaxRetries)}");
            RequireAtMost(errors, retry.MaxBackoffMs, MaxBackoffMs, $"{RetryKey}:{nameof(retry.MaxBackoffMs)}");
        }

        return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
    }

    private static bool IsLegalModel(string model)
    {
        foreach (var c in model)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private static void RequireAtMost(List<string> errors, int value, int maximum, string path)
    {
        if (value > maximum)
        {
            errors.Add($"{path} must be less than or equal to {maximum}.");
        }
    }
}
