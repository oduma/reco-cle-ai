using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;

namespace Reco.Application.SessionHistory.Commands;

/// <summary>Handles <see cref="LogTrackEventCommand"/>.</summary>
public sealed class LogTrackEventCommandHandler(
    ISessionHistoryRepository repository,
    IAppSettingsRepository settings,
    IDateTimeProvider clock)
    : IRequestHandler<LogTrackEventCommand, LogTrackEventResult>
{
    public async Task<LogTrackEventResult> Handle(LogTrackEventCommand request, CancellationToken cancellationToken)
    {
        // Validated up front so client input never reaches a throwing domain factory.
        var eventType = SessionEventType.All.FirstOrDefault(
            t => string.Equals(t.Value, request.EventType, StringComparison.OrdinalIgnoreCase));
        if (eventType is not { IsClientLoggable: true })
        {
            return LogTrackEventResult.InvalidEventType;
        }

        if (string.IsNullOrWhiteSpace(request.Title)
            || string.IsNullOrWhiteSpace(request.Artist)
            || request.DurationSeconds is { } duration && !(duration >= 0))
        {
            return LogTrackEventResult.InvalidTrack;
        }

        var promptSetName = await ActivePromptSetPointer.GetNameAsync(settings, cancellationToken);
        var sessionEvent = SessionEvent.CreateTrackInteraction(
            id: 0,
            eventType,
            request.Timestamp ?? clock.UtcNow,
            promptSetName,
            TrackIdentity.Create(request.Title, request.Artist, request.Album),
            request.DurationSeconds);

        await repository.AddEventAsync(sessionEvent, cancellationToken);
        return LogTrackEventResult.Logged;
    }
}
