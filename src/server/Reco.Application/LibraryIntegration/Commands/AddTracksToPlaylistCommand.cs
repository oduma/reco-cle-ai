using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.LibraryIntegration.Commands;

/// <summary>
/// Appends local tracks to the Clementine playlist (<c>clementine -a &lt;path&gt;...</c>, Phase 4).
/// Expected failures are returned as <see cref="ClementineLaunchResult.Failure"/>.
/// </summary>
/// <param name="FilePaths">Local file paths or <c>file://</c> URIs.</param>
public sealed record AddTracksToPlaylistCommand(IReadOnlyCollection<string> FilePaths) : ICommand<ClementineLaunchResult>;
