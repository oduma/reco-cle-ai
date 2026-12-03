using ConCal.Configuration;
using ConCal.Domain;

namespace ConCal.Tests.Domain;

/// <summary>
/// Epic #94 FR-6 / AC-8, Sub-Issue #103: verbatim raw-path preservation, <c>file://</c> stripping,
/// tolerant UTF-8 percent-decoding, slash normalisation, directory extraction and directory-only
/// token matching. Pure domain code: options are instantiated directly, no mocks.
/// Non-ASCII expectations use explicit <c>\u</c> escapes so the source encoding cannot interfere.
/// </summary>
public sealed class SongPathParserTests
{
    private static CollectionsOptions DefaultOptions() => new()
    {
        PathMatchTokens = ["Pop-Compilations", "SXSW", "Late Night Tales"],
        CaseSensitive = false,
    };

    private static CollectionsOptions Options(List<string>? tokens, bool caseSensitive = false) => new()
    {
        PathMatchTokens = tokens!,
        CaseSensitive = caseSensitive,
    };

    private static void AssertParsed(ParsedSongPath result, string expectedRaw, string expectedDirectory, bool expectedIsCollection)
    {
        result.RawFilePath.Should().Be(expectedRaw);
        result.DirectoryPath.Should().Be(expectedDirectory);
        result.IsCollection.Should().Be(expectedIsCollection);
        result.Should().Be(new ParsedSongPath(expectedRaw, expectedDirectory, expectedIsCollection));
    }

    // ---------------------------------------------------------------------------------------
    // Scheme stripping, drive letters, UNC and plain Windows paths (default tokens).
    // ---------------------------------------------------------------------------------------

    public static TheoryData<string, string, bool> SchemeAndPlatformRows => new()
    {
        // POSIX file URI keeps its leading slash; %20 decoded in the (discarded) filename.
        { "file:///Music/Pop-Compilations/01%20Song.mp3", "/Music/Pop-Compilations", true },
        // Windows file URI: "/C:" leading slash stripped so it matches the plain Windows form.
        { "file:///C:/Music/SXSW/track.mp3", "C:/Music/SXSW", true },
        { @"C:\Music\SXSW\track.mp3", "C:/Music/SXSW", true },
        // Upper-case scheme, lower-case drive, backslashes after the drive.
        { @"FILE:///c:\Music\SXSW\t.mp3", "c:/Music/SXSW", true },
        // Mixed-case scheme.
        { "File:///Music/SXSW/t.mp3", "/Music/SXSW", true },
        // Plain Windows path with spaces in a multi-word token.
        { @"C:\Music\Late Night Tales\track.mp3", "C:/Music/Late Night Tales", true },
        // UNC-style URIs strip "file://" cleanly.
        { "file://server/share/SXSW/track.mp3", "server/share/SXSW", true },
        { "file://nas/Music/SXSW/track.mp3", "nas/Music/SXSW", true },
        // Non-letter after the leading slash is not a drive: slash kept.
        { "file:///1:/Music/x.mp3", "/1:/Music", false },
        // Only the "file://" scheme is stripped; "file:/" is just text.
        { "file:/Music/SXSW/x.mp3", "file:/Music/SXSW", true },
    };

    [Theory]
    [MemberData(nameof(SchemeAndPlatformRows))]
    public void Parse_SchemeAndPlatformPaths_NormalizeDirectoryAndDetectCollection(
        string raw, string expectedDirectory, bool expectedIsCollection)
    {
        var result = SongPathParser.Parse(raw, DefaultOptions());

        AssertParsed(result, raw, expectedDirectory, expectedIsCollection);
    }

    // ---------------------------------------------------------------------------------------
    // Percent-decoding (valid, multi-byte, literal '+', literal non-ASCII).
    // ---------------------------------------------------------------------------------------

    public static TheoryData<string, string, bool> PercentDecodingRows => new()
    {
        { "/Music/Caf%C3%A9/x.mp3", "/Music/Caf\u00E9", false },
        // Lower-case hex digits are valid too.
        { "/Music/Caf%c3%a9/x.mp3", "/Music/Caf\u00E9", false },
        // Three-byte UTF-8 sequence: right single quotation mark.
        { "/Music/Guns N%E2%80%99 Roses/x.mp3", "/Music/Guns N\u2019 Roses", false },
        // Encoded backslash is decoded first, then normalised to '/'.
        { "/Music/A%5CB/x.mp3", "/Music/A/B", false },
        { "/Music/A%5cB/x.mp3", "/Music/A/B", false },
        // Encoded forward slash becomes a separator.
        { "/Music/A%2FB/x.mp3", "/Music/A/B", false },
        // Literal '+' is never treated as a space.
        { "/Music/Rock+Roll/x.mp3", "/Music/Rock+Roll", false },
        { "/Music/Rock%2BRoll/x.mp3", "/Music/Rock+Roll", false },
        // Already-decoded literal non-ASCII characters survive untouched.
        { "/M\u00FAsica/x.mp3", "/M\u00FAsica", false },
        // Literal surrogate pair (U+1F3B5 musical note) survives untouched.
        { "/Music/\uD83C\uDFB5 Mix/x.mp3", "/Music/\uD83C\uDFB5 Mix", false },
        // Decoded token still participates in collection matching.
        { "/Music/Late%20Night%20Tales/x.mp3", "/Music/Late Night Tales", true },
    };

    [Theory]
    [MemberData(nameof(PercentDecodingRows))]
    public void Parse_PercentEncodedPaths_DecodeAsUtf8(
        string raw, string expectedDirectory, bool expectedIsCollection)
    {
        var result = SongPathParser.Parse(raw, DefaultOptions());

        AssertParsed(result, raw, expectedDirectory, expectedIsCollection);
    }

    // ---------------------------------------------------------------------------------------
    // Malformed escapes and invalid UTF-8: never throw, keep malformed '%' verbatim.
    // ---------------------------------------------------------------------------------------

    public static TheoryData<string, string, bool> MalformedEscapeRows => new()
    {
        { "/Music/100%_pure/x.mp3", "/Music/100%_pure", false },
        { "/Music/%ZZ/x.mp3", "/Music/%ZZ", false },
        // Trailing '%' and truncated '%2' sit in the filename part.
        { "/Music/x%", "/Music", false },
        { "/Music/x%2", "/Music", false },
        // Truncated escape right before a separator.
        { "/Music/A%2/x.mp3", "/Music/A%2", false },
        // Valid and malformed escapes in the same path.
        { "/A%20B/100%_x/t.mp3", "/A B/100%_x", false },
        // Bare '%' followed by a valid escape: first '%' literal, "%41" decoded.
        { "/M%%41/x.mp3", "/M%A", false },
        // One hex digit then non-hex.
        { "/Music/%4G/x.mp3", "/Music/%4G", false },
        // Invalid UTF-8 lead byte becomes U+FFFD.
        { "/Music/%FF/x.mp3", "/Music/\uFFFD", false },
        // Truncated multi-byte sequence becomes U+FFFD; following ASCII preserved.
        { "/Music/A%C3/x.mp3", "/Music/A\uFFFD", false },
        // Invalid byte mixed with a valid multi-byte sequence.
        { "/Music/%FF%C3%A9/x.mp3", "/Music/\uFFFD\u00E9", false },
        // Malformed escape does not prevent collection matching.
        { "/Music/SXSW 100%/x.mp3", "/Music/SXSW 100%", true },
    };

    [Theory]
    [MemberData(nameof(MalformedEscapeRows))]
    public void Parse_MalformedEscapes_DoNotThrowAndKeepPercentVerbatim(
        string raw, string expectedDirectory, bool expectedIsCollection)
    {
        var act = () => SongPathParser.Parse(raw, DefaultOptions());

        var result = act.Should().NotThrow().Subject;
        AssertParsed(result, raw, expectedDirectory, expectedIsCollection);
    }

    // ---------------------------------------------------------------------------------------
    // Directory extraction edge cases (no slash, root, trailing slash, empty, degenerate URIs).
    // ---------------------------------------------------------------------------------------

    public static TheoryData<string, string, bool> DirectoryExtractionRows => new()
    {
        { "track.mp3", "", false },
        { "", "", false },
        { "/track.mp3", "", false },
        { "/Music/SXSW/", "/Music/SXSW", true },
        { @"C:\Music\SXSW\", "C:/Music/SXSW", true },
        // Token in the filename only, with no directory: never a collection.
        { "SXSW.mp3", "", false },
        // Degenerate URIs and short strings must not throw.
        { "file:///", "", false },
        { "file://", "", false },
        { "FILE://", "", false },
        { "/C", "", false },
        { "/", "", false },
        { "file:///C", "", false },
        { "file:///C:", "", false },
        { "file:///C:/", "C:", false },
        { "file:///C:/track.mp3", "C:", false },
    };

    [Theory]
    [MemberData(nameof(DirectoryExtractionRows))]
    public void Parse_DirectoryExtractionEdgeCases_DoNotThrow(
        string raw, string expectedDirectory, bool expectedIsCollection)
    {
        var act = () => SongPathParser.Parse(raw, DefaultOptions());

        var result = act.Should().NotThrow().Subject;
        AssertParsed(result, raw, expectedDirectory, expectedIsCollection);
    }

    [Fact]
    public void Parse_NullRawFilename_YieldsEmptyRawAndDirectory()
    {
        var result = SongPathParser.Parse(null, DefaultOptions());

        AssertParsed(result, "", "", false);
    }

    // ---------------------------------------------------------------------------------------
    // RawFilePath is always the input verbatim (no trim, decode, slash or scheme change).
    // ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData("file:///Music/Pop-Compilations/01%20Song.mp3")]
    [InlineData(@"C:\Music\SXSW\track.mp3")]
    [InlineData(@"FILE:///c:\Music\SXSW\t.mp3")]
    [InlineData("  /Music/SXSW/x.mp3  ")]
    [InlineData("/Music/Caf%C3%A9/x.mp3")]
    [InlineData("/Music/%FF/x.mp3")]
    [InlineData("/Music/Rock+Roll/x.mp3")]
    [InlineData("   ")]
    public void Parse_RawFilePath_IsInputVerbatim(string raw)
    {
        SongPathParser.Parse(raw, DefaultOptions()).RawFilePath.Should().Be(raw);
    }

    [Fact]
    public void Parse_SurroundingWhitespace_IsNotTrimmedFromDirectory()
    {
        var raw = "  /Music/SXSW/x.mp3  ";

        AssertParsed(SongPathParser.Parse(raw, DefaultOptions()), raw, "  /Music/SXSW", true);
    }

    // ---------------------------------------------------------------------------------------
    // Token matching: directory-only, case sensitivity, empty/null/whitespace tokens, no trim.
    // ---------------------------------------------------------------------------------------

    private const string SxswPath = "/Music/SXSW/x.mp3";

    public static TheoryData<List<string>?, bool, string, string, bool> TokenRows => new()
    {
        // Empty token list disables collection matching.
        { new List<string>(), false, SxswPath, "/Music/SXSW", false },
        // Null token list treated as empty (no throw).
        { null, false, SxswPath, "/Music/SXSW", false },
        // Empty and whitespace-only tokens are ignored (they would otherwise match everything).
        { new List<string> { "", "  " }, false, SxswPath, "/Music/SXSW", false },
        { new List<string> { "", "  " }, true, SxswPath, "/Music/SXSW", false },
        // Whitespace tokens ignored but a real token in the same list still matches.
        { new List<string> { "", "  ", "SXSW" }, false, SxswPath, "/Music/SXSW", true },
        // Case sensitivity.
        { new List<string> { "sxsw" }, true, SxswPath, "/Music/SXSW", false },
        { new List<string> { "sxsw" }, false, SxswPath, "/Music/SXSW", true },
        { new List<string> { "SXSW" }, true, SxswPath, "/Music/SXSW", true },
        { new List<string> { "SXSW" }, false, "/music/sxsw/x.mp3", "/music/sxsw", true },
        // Tokens are matched as-is: surrounding spaces are not trimmed.
        { new List<string> { " SXSW " }, false, SxswPath, "/Music/SXSW", false },
        { new List<string> { " SXSW " }, false, "/Music/Live SXSW Set/x.mp3", "/Music/Live SXSW Set", true },
        // Substring containment within the directory.
        { new List<string> { "SXSW" }, false, "/Music/SXSW-2019/x.mp3", "/Music/SXSW-2019", true },
        // Filename-only match never counts.
        { new List<string> { "SXSW" }, false, "/Music/Albums/SXSW Live.mp3", "/Music/Albums", false },
        // Token in the filename with no directory at all.
        { new List<string> { "SXSW" }, false, "SXSW Live.mp3", "", false },
        // Token compared against the decoded, slash-normalised directory.
        { new List<string> { "Caf\u00E9" }, true, "/Music/Caf%C3%A9/x.mp3", "/Music/Caf\u00E9", true },
        { new List<string> { "A/B" }, true, @"C:\Music\A\B\x.mp3", "C:/Music/A/B", true },
        // Second token in the list matches.
        { new List<string> { "Nope", "Late Night Tales" }, false, @"C:\Late Night Tales\x.mp3", "C:/Late Night Tales", true },
    };

    [Theory]
    [MemberData(nameof(TokenRows))]
    public void Parse_TokenMatching_AppliesToDirectoryOnly(
        List<string>? tokens, bool caseSensitive, string raw, string expectedDirectory, bool expectedIsCollection)
    {
        var options = Options(tokens, caseSensitive);

        var act = () => SongPathParser.Parse(raw, options);

        var result = act.Should().NotThrow().Subject;
        AssertParsed(result, raw, expectedDirectory, expectedIsCollection);
    }

    [Fact]
    public void Parse_FilenameOnlyTokenMatch_WithDefaultOptions_IsNotCollection()
    {
        var raw = "/Music/Albums/SXSW Live.mp3";

        AssertParsed(SongPathParser.Parse(raw, DefaultOptions()), raw, "/Music/Albums", false);
    }

    [Fact]
    public void Parse_DoesNotMutateOptions()
    {
        var options = DefaultOptions();

        SongPathParser.Parse(@"C:\Music\SXSW\track.mp3", options);

        options.PathMatchTokens.Should().Equal("Pop-Compilations", "SXSW", "Late Night Tales");
        options.CaseSensitive.Should().BeFalse();
    }

    // ---------------------------------------------------------------------------------------
    // Guard clause.
    // ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/Music/SXSW/x.mp3")]
    public void Parse_NullOptions_ThrowsArgumentNullException(string? raw)
    {
        var act = () => SongPathParser.Parse(raw, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("options");
    }
}
