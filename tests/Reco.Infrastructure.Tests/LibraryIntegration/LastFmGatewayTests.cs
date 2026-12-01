// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #53, Epic #3 FR-4.3 / AC-10) - LastFmGateway : ILastFmGateway.
//
//   * settings via IAppSettingsReader: LASTFM_API_KEY (blank → warning + uncached null),
//     LASTFM_BASE_URL (fallback SettingDefaults)
//   * GET {base}/?method=album.getInfo&artist=..&album=..&api_key=..&format=json when the album is known;
//     no art (or no album) → GET {base}/?method=track.getInfo&artist=..&track=..&api_key=..&format=json
//   * image priority: extralarge → large → medium (blank URLs ignored, other sizes ignored)
//   * the final result (including null) is cached in the Singleton LastFmArtCache, keyed
//     case-insensitively by "artist|title" (album is not part of the key, as in the legacy service)
//   * failures (HTTP errors, malformed JSON, Last.fm "error" payloads, HttpClient timeouts) → null;
//     caller cancellation propagates as OperationCanceledException
//   * the API key is never written to the log
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class LastFmGatewayTests
{
    private const string ApiKey = "lastfm-secret-key-123";
    private const string BaseUrl = "https://lastfm.example.test/2.0/";

    private readonly FakeHttpMessageHandler _handler = new();
    private readonly CapturingLogger<LastFmGateway> _logger = new();
    private readonly LastFmArtCache _cache = new();
    private readonly FakeSettingsReader _settings = new FakeSettingsReader()
        .Set(AppSettingKeys.LastFmApiKey, ApiKey)
        .Set(AppSettingKeys.LastFmBaseUrl, BaseUrl);

    private static readonly TrackIdentity KindOfBlue = TrackIdentity.Create("So What", "Miles Davis", "Kind of Blue");
    private static readonly TrackIdentity NoAlbum = TrackIdentity.Create("So What", "Miles Davis");

    private LastFmGateway CreateSut() => new(new HttpClient(_handler), _cache, _settings, _logger);

    private static object[] Images(params (string Size, string Url)[] images) =>
        [.. images.Select(i => (object)new Dictionary<string, string> { ["size"] = i.Size, ["#text"] = i.Url })];

    private static string AlbumJson(params (string Size, string Url)[] images) =>
        JsonSerializer.Serialize(new { album = new { image = Images(images) } });

    private static string TrackJson(params (string Size, string Url)[] images) =>
        JsonSerializer.Serialize(new { track = new { album = new { image = Images(images) } } });

    private static Dictionary<string, string> Query(Uri uri) =>
        uri.Query.TrimStart('?').Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));

    // ── album.getInfo ────────────────────────────────────────────────────────

    [Fact]
    public async Task KnownAlbum_CallsAlbumGetInfo_AndReturnsExtraLarge()
    {
        _handler.Respond(HttpStatusCode.OK, AlbumJson(
            ("small", "https://img/s.jpg"), ("large", "https://img/l.jpg"), ("extralarge", "https://img/xl.jpg")));

        var art = await CreateSut().GetAlbumArtUrlAsync(KindOfBlue);

        art.Should().Be("https://img/xl.jpg");
        var uri = _handler.Requests.Single().Uri;
        uri.GetLeftPart(UriPartial.Path).Should().Be(BaseUrl);
        Query(uri).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["method"] = "album.getInfo",
            ["artist"] = "Miles Davis",
            ["album"] = "Kind of Blue",
            ["api_key"] = ApiKey,
            ["format"] = "json",
        });
        _handler.Requests.Single().Method.Should().Be(HttpMethod.Get);
    }

    [Fact]
    public async Task QueryValues_AreEscaped()
    {
        _handler.Respond(HttpStatusCode.OK, TrackJson(("large", "https://img/l.jpg")));

        await CreateSut().GetAlbumArtUrlAsync(TrackIdentity.Create("Rock & Roll", "Simon & Garfunkel"));

        var uri = _handler.Requests.Single().Uri;
        uri.Query.Should().Contain("artist=Simon%20%26%20Garfunkel").And.Contain("track=Rock%20%26%20Roll");
    }

    [Fact]
    public async Task ImagePriority_FallsBackToLarge_ThenMedium()
    {
        _handler.Respond(HttpStatusCode.OK, AlbumJson(("medium", "https://img/m.jpg"), ("LARGE", "https://img/l.jpg")));
        (await CreateSut().GetAlbumArtUrlAsync(KindOfBlue)).Should().Be("https://img/l.jpg", "sizes match case-insensitively");

        _handler.Respond(HttpStatusCode.OK, AlbumJson(("small", "https://img/s.jpg"), ("medium", "https://img/m.jpg")));
        (await CreateSut().GetAlbumArtUrlAsync(TrackIdentity.Create("Blue in Green", "Miles Davis", "Kind of Blue")))
            .Should().Be("https://img/m.jpg");
    }

    [Fact]
    public async Task BlankAndMalformedImageEntries_AreIgnored()
    {
        var json = """
            { "album": { "image": [
                "not-an-object",
                { "size": "extralarge", "#text": "   " },
                { "size": "large", "#text": null },
                { "size": null, "#text": "https://img/nosize.jpg" },
                { "#text": "https://img/missing-size.jpg" },
                { "size": "medium" },
                { "size": "medium", "#text": "https://img/m.jpg" }
            ] } }
            """;
        _handler.Respond(HttpStatusCode.OK, json);

        (await CreateSut().GetAlbumArtUrlAsync(KindOfBlue)).Should().Be("https://img/m.jpg");
    }

    // ── track.getInfo fallback ───────────────────────────────────────────────

    [Fact]
    public async Task NoAlbum_CallsTrackGetInfoOnly()
    {
        _handler.Respond(HttpStatusCode.OK, TrackJson(("extralarge", "https://img/track-xl.jpg")));

        var art = await CreateSut().GetAlbumArtUrlAsync(NoAlbum);

        art.Should().Be("https://img/track-xl.jpg");
        Query(_handler.Requests.Single().Uri).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["method"] = "track.getInfo",
            ["artist"] = "Miles Davis",
            ["track"] = "So What",
            ["api_key"] = ApiKey,
            ["format"] = "json",
        });
    }

    [Theory]
    [InlineData("""{ "album": { "image": [ { "size": "small", "#text": "https://img/s.jpg" } ] } }""")]
    [InlineData("""{ "album": { "image": "not-an-array" } }""")]
    [InlineData("""{ "album": { "name": "no images" } }""")]
    [InlineData("""{ "other": {} }""")]
    [InlineData("""{ "error": 6, "message": "Album not found" }""")]
    public async Task AlbumWithoutArt_FallsBackToTrackGetInfo(string albumJson)
    {
        _handler.Respond(HttpStatusCode.OK, albumJson)
            .Respond(HttpStatusCode.OK, TrackJson(("large", "https://img/track-l.jpg")));

        var art = await CreateSut().GetAlbumArtUrlAsync(KindOfBlue);

        art.Should().Be("https://img/track-l.jpg");
        _handler.Requests.Select(r => Query(r.Uri)["method"]).Should().Equal("album.getInfo", "track.getInfo");
    }

    [Fact]
    public async Task AlbumHttpError_IsLoggedAndFallsBackToTrackGetInfo()
    {
        _handler.Respond(HttpStatusCode.InternalServerError)
            .Respond(HttpStatusCode.OK, TrackJson(("medium", "https://img/track-m.jpg")));

        var art = await CreateSut().GetAlbumArtUrlAsync(KindOfBlue);

        art.Should().Be("https://img/track-m.jpg");
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Text.Contains("album.getInfo failed"));
    }

    [Theory]
    [InlineData("""{ "error": 6, "message": "Track not found" }""")]
    [InlineData("""{ "track": { "album": { "image": [] } } }""")]
    [InlineData("""{ "track": { "name": "no album" } }""")]
    [InlineData("""{ "track": "flat" }""")]
    [InlineData("[]")]
    [InlineData("not json at all")]
    public async Task NoArtAnywhere_ReturnsNull(string trackJson)
    {
        _handler.Respond(HttpStatusCode.OK, trackJson);

        (await CreateSut().GetAlbumArtUrlAsync(NoAlbum)).Should().BeNull();
    }

    [Fact]
    public async Task NetworkFailure_ReturnsNull_AndLogsWarning()
    {
        _handler.Throw(new HttpRequestException("connection refused"));

        (await CreateSut().GetAlbumArtUrlAsync(NoAlbum)).Should().BeNull();

        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Text.Contains("track.getInfo failed"));
    }

    [Fact]
    public async Task HttpClientTimeout_IsNotCallerCancellation_AndReturnsNull()
    {
        _handler.Throw(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));

        (await CreateSut().GetAlbumArtUrlAsync(NoAlbum)).Should().BeNull();
    }

    [Fact]
    public async Task CallerCancellation_Propagates_AndCachesNothing()
    {
        using var cts = new CancellationTokenSource();
        _handler.Enqueue((_, ct) =>
        {
            cts.Cancel();
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        });

        var act = () => CreateSut().GetAlbumArtUrlAsync(KindOfBlue, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _cache.TryGet("Miles Davis|So What", out _).Should().BeFalse();
    }

    // ── caching ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Result_IsCachedCaseInsensitively_AcrossGatewayInstances()
    {
        _handler.Respond(HttpStatusCode.OK, AlbumJson(("extralarge", "https://img/xl.jpg")));

        var first = await CreateSut().GetAlbumArtUrlAsync(KindOfBlue);
        var second = await CreateSut().GetAlbumArtUrlAsync(TrackIdentity.Create("SO WHAT", "miles davis", "Other Album"));

        first.Should().Be("https://img/xl.jpg");
        second.Should().Be(first);
        _handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task NullResult_IsCachedToo()
    {
        _handler.Respond(HttpStatusCode.OK, """{ "error": 6 }""");

        (await CreateSut().GetAlbumArtUrlAsync(NoAlbum)).Should().BeNull();
        (await CreateSut().GetAlbumArtUrlAsync(NoAlbum)).Should().BeNull();

        _handler.Requests.Should().ContainSingle();
        _cache.TryGet("miles davis|so what", out var cached).Should().BeTrue();
        cached.Should().BeNull();
    }

    // ── settings ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankApiKey_WarnsAndReturnsUncachedNull(string blankKey)
    {
        _settings.Set(AppSettingKeys.LastFmApiKey, blankKey);

        (await CreateSut().GetAlbumArtUrlAsync(KindOfBlue)).Should().BeNull();

        _handler.Requests.Should().BeEmpty();
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Text.Contains("LASTFM_API_KEY"));

        _settings.Set(AppSettingKeys.LastFmApiKey, ApiKey);
        _handler.Respond(HttpStatusCode.OK, AlbumJson(("large", "https://img/l.jpg")));
        (await CreateSut().GetAlbumArtUrlAsync(KindOfBlue)).Should().Be("https://img/l.jpg", "the earlier null was not cached");
    }

    [Fact]
    public async Task MissingSettings_UseTheDefaultBaseUrl_AndAnEmptyKeyFallback()
    {
        var settings = new FakeSettingsReader().Set(AppSettingKeys.LastFmApiKey, ApiKey);
        _handler.Respond(HttpStatusCode.OK, TrackJson(("large", "https://img/l.jpg")));
        var sut = new LastFmGateway(new HttpClient(_handler), _cache, settings, _logger);

        await sut.GetAlbumArtUrlAsync(NoAlbum);

        _handler.Requests.Single().Uri.GetLeftPart(UriPartial.Path).Should().Be(SettingDefaults.All[AppSettingKeys.LastFmBaseUrl]);
        settings.StringReads.Should().Contain((AppSettingKeys.LastFmApiKey, string.Empty))
            .And.Contain((AppSettingKeys.LastFmBaseUrl, SettingDefaults.All[AppSettingKeys.LastFmBaseUrl]));
    }

    [Fact]
    public async Task BaseUrlWithoutTrailingSlash_IsNormalized()
    {
        _settings.Set(AppSettingKeys.LastFmBaseUrl, "https://lastfm.example.test/2.0");
        _handler.Respond(HttpStatusCode.OK, TrackJson(("large", "https://img/l.jpg")));

        await CreateSut().GetAlbumArtUrlAsync(NoAlbum);

        _handler.Requests.Single().Uri.GetLeftPart(UriPartial.Path).Should().Be("https://lastfm.example.test/2.0/");
    }

    [Fact]
    public async Task ApiKey_IsNeverLogged()
    {
        _handler.Respond(HttpStatusCode.InternalServerError)
            .Throw(new HttpRequestException("boom"));

        await CreateSut().GetAlbumArtUrlAsync(KindOfBlue);

        _logger.Entries.Should().NotBeEmpty();
        _logger.AllText.Should().NotContain(ApiKey);
    }

    [Fact]
    public async Task NullTrack_Throws()
    {
        var act = () => CreateSut().GetAlbumArtUrlAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("track");
    }

    // ── cache ────────────────────────────────────────────────────────────────

    [Fact]
    public void ArtCache_StoresAndOverwritesCaseInsensitively()
    {
        var cache = new LastFmArtCache();

        cache.TryGet("A|B", out _).Should().BeFalse();
        cache.Set("A|B", "one");
        cache.Set("a|b", "two");

        cache.TryGet("A|b", out var value).Should().BeTrue();
        value.Should().Be("two");
    }
}
