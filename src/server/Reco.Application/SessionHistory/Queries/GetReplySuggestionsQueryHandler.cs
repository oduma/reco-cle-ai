using MediatR;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Models;
using Reco.Application.SessionHistory.Abstractions;

namespace Reco.Application.SessionHistory.Queries;

/// <summary>Handles <see cref="GetReplySuggestionsQuery"/>.</summary>
public sealed class GetReplySuggestionsQueryHandler(
    ISessionHistoryRepository repository,
    TrackEnricher enricher)
    : IRequestHandler<GetReplySuggestionsQuery, TrackEnrichmentResult?>
{
    public async Task<TrackEnrichmentResult?> Handle(GetReplySuggestionsQuery request, CancellationToken cancellationToken)
    {
        var tracks = await repository.GetSuggestionsAsync(request.ReplyId, cancellationToken);
        return tracks is null ? null : await enricher.EnrichAsync(tracks, cancellationToken);
    }
}
