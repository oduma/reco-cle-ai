using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Models;

namespace Reco.Application.SessionHistory.Queries;

/// <summary>
/// Returns the active conversation of the active prompt set plus its active reply id, for page-load
/// hydration (Phase 9; Epic #3 FR-2.2).
/// </summary>
public sealed record GetSessionHistoryQuery : IQuery<SessionHistorySnapshot>;
