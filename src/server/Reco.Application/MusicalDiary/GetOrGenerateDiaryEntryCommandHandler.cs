using System.Globalization;
using System.Text;
using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Application.MusicalDiary.Exceptions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.MusicalDiary;

/// <summary>Handles <see cref="GetOrGenerateDiaryEntryCommand"/>.</summary>
public sealed class GetOrGenerateDiaryEntryCommandHandler(
    IDiaryRepository repository,
    IGeminiGateway gemini,
    IOllamaGateway ollama,
    IAppSettingsReader settings,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<GetOrGenerateDiaryEntryCommand, DiaryEntryResult>
{
    /// <exception cref="DomainException">The date is malformed, today or in the future.</exception>
    /// <exception cref="DiaryNoActivityException">The day has no user prompts.</exception>
    public async Task<DiaryEntryResult> Handle(GetOrGenerateDiaryEntryCommand request, CancellationToken cancellationToken)
    {
        var date = DiaryDate.Parse(request.Date);
        date.EnsureIsPastDate(clock.UtcToday);

        if (!request.Force && await repository.GetAsync(date, cancellationToken) is { } cached)
        {
            return new DiaryEntryResult(cached.Content, IsFromCache: true, cached.CreatedAt);
        }

        var activity = await repository.GetDayActivityAsync(date, cancellationToken)
            ?? throw new DiaryNoActivityException(date);

        var (gateway, model) = await ResolveProviderAsync(request.Provider, cancellationToken);
        var content = await gateway.GenerateDiaryEntryAsync(BuildDiaryPrompt(date, activity), model, cancellationToken);

        var entry = DiaryEntry.Create(date, content, clock.UtcToday, clock.UtcNow, wasForcedRegeneration: request.Force);
        await repository.SaveAsync(entry, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await dispatcher.DispatchAsync([.. entry.DomainEvents], cancellationToken);
        entry.ClearDomainEvents();

        return new DiaryEntryResult(entry.Content, IsFromCache: false, entry.CreatedAt);
    }

    private async Task<(ILlmGateway Gateway, string? Model)> ResolveProviderAsync(
        string? provider, CancellationToken cancellationToken)
    {
        var preference = ProviderPreference.From(provider);
        if (preference == ProviderPreference.InnerWhisper)
        {
            return (ollama, await ReadModelAsync(AppSettingKeys.OllamaWhisperModel, cancellationToken));
        }

        if (preference == ProviderPreference.InnerShout)
        {
            return (ollama, await ReadModelAsync(AppSettingKeys.OllamaShoutModel, cancellationToken));
        }

        return (gemini, null);
    }

    private Task<string> ReadModelAsync(string key, CancellationToken cancellationToken) =>
        settings.GetStringAsync(SettingKey.Create(key), SettingDefaults.All[key], cancellationToken);

    /// <summary>
    /// Byte-identical port of the legacy <c>DiaryService.BuildDiaryPrompt</c>
    /// (<see cref="StringBuilder.AppendLine()"/> line endings, trailing whitespace trimmed).
    /// </summary>
    private static string BuildDiaryPrompt(DiaryDate date, DiaryDayActivity activity)
    {
        var lines = new StringBuilder();
        lines.AppendLine($"Date: {date.Value}");
        lines.AppendLine();
        lines.AppendLine("User's music exploration prompts throughout this day:");
        lines.AppendLine();

        foreach (var prompt in activity.Prompts)
        {
            var timeLabel = prompt.Timestamp.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
            var moodTag = prompt.Mood.IsNormal ? string.Empty : $" [{prompt.Mood.Name}]";
            lines.AppendLine($"- {timeLabel}{moodTag}: {prompt.Prompt}");
        }

        return lines.ToString().TrimEnd();
    }
}
