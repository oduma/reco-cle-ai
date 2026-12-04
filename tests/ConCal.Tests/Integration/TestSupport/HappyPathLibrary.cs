namespace ConCal.Tests.Integration.TestSupport;

/// <summary>
/// The PRD §7 happy-path fixture library (scenarios 1 and 7): a collection path, a non-collection path whose
/// <i>filename</i> holds a collection token, featured artists and a remixer in a title, a VA album with a curator, a
/// blank title, a fully untagged song, and the variant pairs Björk/Bjork, R.E.M./REM and Jay-Z/Jay Z.
/// </summary>
internal static class HappyPathLibrary
{
    public const string Collection = "file:///Music/Pop-Compilations/Album1/track.flac";
    public const string NotCollection = "file:///Music/Artist%20Name/Album/Pop-Compilations-Bonus.flac";
    public const string FeaturedAndRemix = "file:///Music/Jay-Z/Hits/song.mp3";
    public const string VariousArtists = "file:///Music/Mixes/Fabric%2050/01.mp3";
    public const string BlankTitle = "file:///Music/R.E.M/Out%20of%20Time/blank.mp3";
    public const string Untagged = "file:///Music/Unknown/untagged.mp3";
    public const string RemVariant = "file:///Music/REM/Automatic/drive.mp3";

    public const string FeaturedTitle = "Run This Town (feat. Kanye West) [DJ Remixer Remix]";
    public const string JayZCredit = "Jay-Z feat. Rihanna";
    public const string VaAlbum = "Fabric 50 mixed by Curator One";
    public const string BlankTitleValue = "   ";

    public static void Seed(ConCalRunHarness harness)
    {
        harness.AddSong(Collection, "Hyperballad", "Björk", "", "Album1", "");
        harness.AddSong(NotCollection, "Bonus", "Bjork", "Bjork", "Bonus Album", "");
        harness.AddSong(FeaturedAndRemix, FeaturedTitle, JayZCredit, "Jay-Z", "The Blueprint 3", "Shawn Carter");
        harness.AddSong(VariousArtists, "Intro", "Jay Z", "Various Artists", VaAlbum, "");
        harness.AddSong(BlankTitle, BlankTitleValue, "R.E.M.", "R.E.M.", "Out of Time", "Michael Stipe");
        harness.AddSong(Untagged, null, null, null, null, null);
        harness.AddSong(RemVariant, "Drive", "REM", "", "Automatic for the People", "");
    }

    /// <summary>The fixture-only LLM lookup table: one split credit, one curated album, one title with a feature and a remixer.</summary>
    public static ScriptedLlmGateway CreateGateway()
    {
        var gateway = new ScriptedLlmGateway();
        gateway.Credits[JayZCredit] = (["Jay-Z"], ["Rihanna"]);
        gateway.AlbumCurators[VaAlbum] = ["Curator One"];
        gateway.Titles[FeaturedTitle] = (["Kanye West"], ["DJ Remixer"]);
        return gateway;
    }
}
