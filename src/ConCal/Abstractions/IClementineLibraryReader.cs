using ConCal.Domain;

namespace ConCal.Abstractions;

/// <summary>
/// Read-only port over the Clementine library database. Frozen contract (CN-1): implementations
/// live outside <c>ConCal.Abstractions</c> and must not change this signature.
/// </summary>
public interface IClementineLibraryReader
{
    /// <summary>Reads every song row from the Clementine library.</summary>
    Task<IReadOnlyList<ClementineSong>> ReadAllSongsAsync(CancellationToken cancellationToken = default);
}
