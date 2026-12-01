using Reco.Domain.Common;

namespace Reco.Domain.Recommendations.Events;

/// <summary>
/// Raised when an AI reply produced a batch of track recommendations.
/// </summary>
/// <param name="PromptSetName">The prompt set active for the request.</param>
/// <param name="ProviderUsed">The provider that produced the reply.</param>
/// <param name="TrackCount">The number of tracks recommended.</param>
/// <param name="AiReplyId">The session event id of the AI reply.</param>
/// <param name="OccurredOn">When the recommendations were generated.</param>
public sealed record RecommendationsGeneratedEvent(
    string PromptSetName,
    ProviderPreference ProviderUsed,
    int TrackCount,
    int AiReplyId,
    DateTimeOffset OccurredOn) : IDomainEvent;
