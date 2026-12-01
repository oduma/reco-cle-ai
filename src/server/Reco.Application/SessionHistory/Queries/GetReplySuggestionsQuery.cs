using Reco.Application.Common.Abstractions;
using Reco.Application.Recommendations.Models;

namespace Reco.Application.SessionHistory.Queries;

/// <summary>
/// Returns the tracks suggested by an AI reply, re-annotated with their current local library status
/// and album art (Phase 9 rewind; Epic #3 FR-2.2), or <see langword="null"/> when the reply has no
/// stored suggestions (maps to 404).
/// </summary>
/// <param name="ReplyId">The AI reply event id.</param>
public sealed record GetReplySuggestionsQuery(int ReplyId) : IQuery<TrackEnrichmentResult?>;
