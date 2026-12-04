using ConCal.Domain;

namespace ConCal.Tests.Pipeline.Planning;

/// <summary>Terse factory for <see cref="ClementineSong"/> test rows.</summary>
internal static class Songs
{
    public static ClementineSong Song(
        string filename,
        string artist = "",
        string albumArtist = "",
        string album = "",
        string composer = "")
        => new(filename, "Title " + filename, artist, albumArtist, album, composer);
}
