namespace ConCal.Domain;

/// <summary>A song row read from the Clementine library, carrying the raw credit fields.</summary>
public sealed record ClementineSong(
    string Filename,
    string Title,
    string Artist,
    string AlbumArtist,
    string Album,
    string Composer);
