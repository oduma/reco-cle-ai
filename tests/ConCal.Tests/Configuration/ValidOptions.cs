using ConCal.Configuration;

namespace ConCal.Tests.Configuration;

/// <summary>Builds a fully valid <see cref="ConCalOptions"/> that individual tests mutate into one invalid state.</summary>
internal static class ValidOptions
{
    public const string ClementinePath = "/data/clementine.db";
    public const string OutputPath = "/data/music_connections.db";

    public static ConCalOptions Create()
    {
        var options = new ConCalOptions();
        options.Database.ClementineDbPath = ClementinePath;
        options.Database.OutputDbPath = OutputPath;
        return options;
    }
}
