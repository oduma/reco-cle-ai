using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// Identifies a track by title, artist and optional album, with normalized forms for matching.
/// </summary>
public sealed class TrackIdentity : ValueObject
{
    private TrackIdentity(string title, string artist, string? album)
    {
        Title = title;
        Artist = artist;
        Album = album;
        NormalizedTitle = TrackMatchingPolicy.Normalize(title);
        NormalizedArtist = TrackMatchingPolicy.Normalize(artist);
        CacheKey = $"{NormalizedArtist}||{NormalizedTitle}";
    }

    /// <summary>Gets the trimmed track title.</summary>
    public string Title { get; }

    /// <summary>Gets the trimmed artist name.</summary>
    public string Artist { get; }

    /// <summary>Gets the trimmed album name, or <see langword="null"/> when unknown.</summary>
    public string? Album { get; }

    /// <summary>Gets the title normalized by <see cref="TrackMatchingPolicy.Normalize"/>.</summary>
    public string NormalizedTitle { get; }

    /// <summary>Gets the artist normalized by <see cref="TrackMatchingPolicy.Normalize"/>.</summary>
    public string NormalizedArtist { get; }

    /// <summary>Gets the album-independent cache key: normalized artist, "||", normalized title.</summary>
    public string CacheKey { get; }

    /// <summary>
    /// Creates a track identity. Title and artist are required; a blank album becomes <see langword="null"/>.
    /// </summary>
    /// <exception cref="DomainException">Title or artist is null, empty or whitespace.</exception>
    public static TrackIdentity Create(string? title, string? artist, string? album = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Track title is required.");
        }

        if (string.IsNullOrWhiteSpace(artist))
        {
            throw new DomainException("Track artist is required.");
        }

        return new TrackIdentity(title.Trim(), artist.Trim(), string.IsNullOrWhiteSpace(album) ? null : album.Trim());
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Title;
        yield return Artist;
        yield return Album;
    }
}
