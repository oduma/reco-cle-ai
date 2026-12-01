namespace Reco.Application.LibraryIntegration.Models;

/// <summary>
/// Outcome of asking Clementine to append files to its playlist (<c>clementine -a</c>). Expected
/// failures (missing file, bad URI, launch error) are values, not exceptions. Owned by Phase 3B (#3).
/// </summary>
public sealed record ClementineLaunchResult
{
    private ClementineLaunchResult(string? error) => Error = error;

    /// <summary>Gets the successful result.</summary>
    public static ClementineLaunchResult Success { get; } = new((string?)null);

    /// <summary>Gets whether the files were handed to Clementine.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Gets the user-safe failure reason; <see langword="null"/> on success.</summary>
    public string? Error { get; }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="error"/> is <see langword="null"/>, empty or whitespace.</exception>
    public static ClementineLaunchResult Failure(string error) =>
        string.IsNullOrWhiteSpace(error)
            ? throw new ArgumentException("A failure reason is required.", nameof(error))
            : new ClementineLaunchResult(error);
}
