using Reco.Domain.LibraryIntegration;

namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// Read-only access to the local Clementine library database (<c>CLEMENTINE_DB_PATH</c>).
/// Implemented and consumed by Phase 3B (#3).
/// </summary>
public interface IClementineLibraryGateway
{
    /// <summary>
    /// Loads every library track with a usable title and artist (implementations may cache per
    /// configured path). A missing or unreadable library throws; callers degrade to "not in library"
    /// annotations, as the legacy orchestration does. Phase 3B (#3).
    /// </summary>
    Task<IReadOnlyList<LocalTrackRecord>> LoadInventoryAsync(CancellationToken cancellationToken = default);
}
