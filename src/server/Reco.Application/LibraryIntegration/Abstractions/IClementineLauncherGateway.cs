using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// Launches the Clementine CLI (<c>CLEMENTINE_EXE_PATH -a &lt;path&gt;...</c>) to append local files to
/// the playlist (Phase 4 track actions). Implemented and consumed by Phase 3B (#3).
/// </summary>
public interface IClementineLauncherGateway
{
    /// <summary>
    /// Appends <paramref name="filePaths"/> (local paths or <c>file://</c> URIs) to the Clementine
    /// playlist. Expected failures are returned as <see cref="ClementineLaunchResult.Failure"/>. Phase 3B (#3).
    /// </summary>
    Task<ClementineLaunchResult> AddToPlaylistAsync(
        IReadOnlyCollection<string> filePaths, CancellationToken cancellationToken = default);
}
