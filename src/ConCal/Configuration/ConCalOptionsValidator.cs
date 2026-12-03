using Microsoft.Extensions.Options;

namespace ConCal.Configuration;

/// <summary>
/// Validates every <see cref="ConCalOptions"/> section in a single pass and reports all failures together.
/// </summary>
public sealed class ConCalOptionsValidator : IValidateOptions<ConCalOptions>
{
    private const string ClementineDbPathKey = "Database:ClementineDbPath";
    private const string OutputDbPathKey = "Database:OutputDbPath";
    private const string LlmKey = LlmOptions.SectionName;
    private const string RetryKey = LlmOptions.SectionName + ":" + LlmRetryOptions.SectionName;

    private static readonly string[] AllowedLogLevels =
        ["Trace", "Debug", "Information", "Warning", "Error", "Critical", "None"];

    private static readonly HashSet<string> AllowedLogLevelSet = new(AllowedLogLevels, StringComparer.OrdinalIgnoreCase);

    private readonly StringComparison _pathComparison;

    public ConCalOptionsValidator()
        : this(PathComparison.For(OperatingSystem.IsWindows()))
    {
    }

    internal ConCalOptionsValidator(StringComparison pathComparison) => _pathComparison = pathComparison;

    public ValidateOptionsResult Validate(string? name, ConCalOptions options)
    {
        if (options is null)
        {
            return ValidateOptionsResult.Fail("ConCalOptions must not be null.");
        }

        var errors = new ValidationErrors();
        errors.Section(options.Database, DatabaseOptions.SectionName, d => ValidateDatabase(d, errors));
        errors.Section(options.Collections, CollectionsOptions.SectionName,
            c => errors.RequireListWithoutBlanks(c.PathMatchTokens, $"{CollectionsOptions.SectionName}:{nameof(c.PathMatchTokens)}"));
        errors.Section(options.Filtering, FilteringOptions.SectionName,
            f => errors.RequireListWithoutBlanks(f.VariousArtistsIgnoreList, $"{FilteringOptions.SectionName}:{nameof(f.VariousArtistsIgnoreList)}"));
        errors.Section(options.Llm, LlmKey, l => ValidateLlm(l, errors));
        errors.Section(options.Normalization, NormalizationOptions.SectionName, _ => { });
        errors.Section(options.Logging, LoggingOptions.SectionName, l => ValidateLogging(l, errors));

        return errors.HasAny ? ValidateOptionsResult.Fail(errors.All) : ValidateOptionsResult.Success;
    }

    private void ValidateDatabase(DatabaseOptions database, ValidationErrors errors)
    {
        var clementine = ResolveFullPath(database.ClementineDbPath, ClementineDbPathKey, errors);
        var output = ResolveFullPath(database.OutputDbPath, OutputDbPathKey, errors);

        if (clementine is not null && output is not null && string.Equals(clementine, output, _pathComparison))
        {
            errors.Add($"{OutputDbPathKey} must not resolve to the same file as {ClementineDbPathKey}.");
        }
    }

    /// <summary>Returns the normalized full path, or <see langword="null"/> after recording why it is unusable.</summary>
    private static string? ResolveFullPath(string? path, string key, ValidationErrors errors)
    {
        if (!errors.RequireNotBlank(path, key))
        {
            return null;
        }

        try
        {
            return Path.GetFullPath(path!.Trim());
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            errors.Add($"{key} is not a valid file path.");
            return null;
        }
    }

    private static void ValidateLlm(LlmOptions llm, ValidationErrors errors)
    {
        errors.RequireNotBlank(llm.Model, $"{LlmKey}:{nameof(llm.Model)}");
        errors.RequireAtLeast(llm.CreditBatchSize, 1, $"{LlmKey}:{nameof(llm.CreditBatchSize)}");
        errors.RequireAtLeast(llm.AlbumBatchSize, 1, $"{LlmKey}:{nameof(llm.AlbumBatchSize)}");
        errors.RequireAtLeast(llm.TrackBatchSize, 1, $"{LlmKey}:{nameof(llm.TrackBatchSize)}");
        errors.RequireAtLeast(llm.MaxConcurrency, 1, $"{LlmKey}:{nameof(llm.MaxConcurrency)}");
        errors.RequireAtLeast(llm.RequestTimeoutSeconds, 1, $"{LlmKey}:{nameof(llm.RequestTimeoutSeconds)}");
        errors.RequireAtLeast(llm.MinDelayBetweenRequestsMs, 0, $"{LlmKey}:{nameof(llm.MinDelayBetweenRequestsMs)}");
        errors.RequireAtLeast(llm.MaxConsecutiveBatchFailures, 1, $"{LlmKey}:{nameof(llm.MaxConsecutiveBatchFailures)}");
        errors.Section(llm.Retry, RetryKey, r => ValidateRetry(r, errors));
    }

    private static void ValidateRetry(LlmRetryOptions retry, ValidationErrors errors)
    {
        errors.RequireAtLeast(retry.MaxRetries, 0, $"{RetryKey}:{nameof(retry.MaxRetries)}");
        errors.RequireAtLeast(retry.InitialBackoffMs, 1, $"{RetryKey}:{nameof(retry.InitialBackoffMs)}");

        if (retry.MaxBackoffMs < retry.InitialBackoffMs)
        {
            errors.Add($"{RetryKey}:{nameof(retry.MaxBackoffMs)} must be greater than or equal to {RetryKey}:{nameof(retry.InitialBackoffMs)}.");
        }
    }

    private static void ValidateLogging(LoggingOptions logging, ValidationErrors errors)
    {
        var key = $"{LoggingOptions.SectionName}:{nameof(logging.MinimumLevel)}";
        if (errors.RequireNotBlank(logging.MinimumLevel, key) && !AllowedLogLevelSet.Contains(logging.MinimumLevel))
        {
            errors.Add($"{key} must be one of: {string.Join(", ", AllowedLogLevels)}.");
        }

        errors.RequireAtLeast(
            logging.ProgressReportEveryNBatches, 1, $"{LoggingOptions.SectionName}:{nameof(logging.ProgressReportEveryNBatches)}");
    }
}
