using Reco.Application.Common.Abstractions;

namespace Reco.Application.SessionHistory.Commands;

/// <summary>
/// Clears the conversation memory of the active prompt set: soft-deletes its active events and
/// clears its active reply (Epic #3 FR-2.2). The permanent recommendation history is untouched.
/// </summary>
public sealed record BustSessionMemoryCommand : ICommand;
