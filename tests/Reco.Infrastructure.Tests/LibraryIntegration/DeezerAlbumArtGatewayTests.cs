// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #87, Epic #83 FR-4.2–FR-4.6 / AC-4..AC-8) - DeezerAlbumArtGateway : IAlbumArtGateway.
//
//   * guards: null batch / null element → ArgumentNullException
//   * empty batch or all-cached batch → no settings read, no HTTP
//   * any miss → DEEZER_BASE_URL read exactly once (fallback SettingDefaults) BEFORE Task.WhenAll over misses;
//     output order == input order
//   * GET {baseUrl.Trim().TrimEnd('/')}?q={EscapeDataString(query)}&limit=3 (no API key)
//   * album known → "{Artist} {Album}", null result → "{Artist} {Title}"; album null → title query only
//   * item: first object in data[] whose artist.name (trimmed, OrdinalIgnoreCase) == Artist, else data[0]
//   * image: cover_big (non-blank string, trimmed) → cover_xl → null
//   * non-2xx / exceptions / HttpClient timeout / oversized payload → null + warning (no bodies logged)
//   * caller cancellation → OperationCanceledException, nothing cached
//   * final per-track results (hits and nulls) cached in the shared Singleton AlbumArtCache
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class DeezerAlbumArtGatewayTests
{
    private const string BaseUrl = "https://deezer.example.test/search/album";
    private const string AlbumQuery = "Miles Davis Kind of Blue";
    private const string TitleQuery = "Miles Davis So What";

    private static readonly TrackIdentity KindOfBlue = TrackIdentity.Create("So What", "Miles Davis", "Kind of Blue");
    private static readonly TrackIdentity NoAlbum = TrackIdentity.Create("So What", "Miles Davis");

    private readonly DeezerStubHandler _handler = new();
    private readonly CapturingLogger<DeezerAlbumArtGateway> _logger = new();
    private readonly AlbumArtCache _cache = new();
    private readonly FakeSettingsReader _settings = new FakeSettingsReader().Set(AppSettingKeys.DeezerBaseUrl, BaseUrl);

    private DeezerAlbumArtGateway CreateSut(IAppSettingsReader? settings = null, HttpClient? client = null) =>
        new(client ?? new HttpClient(_handler), _cache, settings ?? _settings, _logger);

    private static string Cover(string url) => $$"""{ "data": [ { "artist": { "name": "Miles Davis" }, "cover_big": "{{url}}" } ] }""";

    private static IAppSettingsReader SubstituteSettings()
    {
        var settings = Substitute.For<IAppSettingsReader>();
        settings.GetStringAsync(Arg.Any<SettingKey>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(BaseUrl);
        return settings;
    }

    private async Task<string?> LookUpAsync(TrackIdentity track) => (await CreateSut().GetAlbumArtUrlsAsync([track])).Single();

    private IEnumerable<string> Warnings => _logger.Entries.Where(e => e.Level == LogLevel.Warning).Select(e => e.Text);

    // ── guards ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task NullBatch_Throws()
    {
        var act = () => CreateSut().GetAlbumArtUrlsAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("tracks");
    }

    [Fact]
    public async Task NullElement_Throws_WithoutHttp()
    {
        var act = () => CreateSut().GetAlbumArtUrlsAsync([KindOfBlue, null!]);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("tracks");
        _handler.Requests.Should().BeEmpty();
    }

    // ── batch boundary ───────────────────────────────────────────────────────

    [Fact]
    public async Task EmptyBatch_ReturnsEmpty_WithoutSettingsOrHttp()
    {
        var settings = SubstituteSettings();

        var result = await CreateSut(settings).GetAlbumArtUrlsAsync([]);

        result.Should().BeEmpty();
        await settings.DidNotReceiveWithAnyArgs().GetStringAsync(default!, default!, default);
        _handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AllCachedBatch_ReturnsCachedResults_WithoutSettingsOrHttp()
    {
        var other = TrackIdentity.Create("Naima", "John Coltrane");
        _cache.Set(KindOfBlue, "https://img/kob.jpg");
        _cache.Set(other, null);
        var settings = SubstituteSettings();

        var result = await CreateSut(settings).GetAlbumArtUrlsAsync([KindOfBlue, other]);

        result.Should().Equal("https://img/kob.jpg", null);
        await settings.DidNotReceiveWithAnyArgs().GetStringAsync(default!, default!, default);
        _handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task MixedBatch_ReadsSettingsOnce_RequestsOnlyMisses_AndPreservesOrder()
    {
        var a = TrackIdentity.Create("A Title", "Artist A");
        var b = TrackIdentity.Create("B Title", "Artist B");
        var c = TrackIdentity.Create("C Title", "Artist C");
        var d = TrackIdentity.Create("D Title", "Artist D");
        _cache.Set(a, "https://img/a.jpg");
        _cache.Set(c, null);
        _handler.OnJson("Artist B B Title", """{ "data": [ { "cover_big": "https://img/b.jpg" } ] }""")
            .OnJson("Artist D D Title", """{ "data": [ { "cover_big": "https://img/d.jpg" } ] }""");
        var settings = SubstituteSettings();
        using var cts = new CancellationTokenSource();

        var result = await CreateSut(settings).GetAlbumArtUrlsAsync([a, b, c, d], cts.Token);

        result.Should().Equal("https://img/a.jpg", "https://img/b.jpg", null, "https://img/d.jpg");
        await settings.ReceivedWithAnyArgs(1).GetStringAsync(default!, default!, default);
        await settings.Received(1).GetStringAsync(
            Arg.Is<SettingKey>(k => k.Value == AppSettingKeys.DeezerBaseUrl),
            SettingDefaults.All[AppSettingKeys.DeezerBaseUrl],
            cts.Token);
        _handler.Queries.Should().BeEquivalentTo("Artist B B Title", "Artist D D Title");
    }

    [Fact]
    public async Task MultiMissBatch_IssuesRequestsConcurrently()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var inFlight = 0;
        Func<CancellationToken, Task<HttpResponseMessage>> gated(string url) => async _ =>
        {
            if (Interlocked.Increment(ref inFlight) == 2)
            {
                gate.SetResult();
            }

            await gate.Task.WaitAsync(TimeSpan.FromSeconds(10));
            return DeezerStubHandler.Json($$"""{ "data": [ { "cover_big": "{{url}}" } ] }""");
        };
        _handler.On("Artist A A Title", gated("https://img/a.jpg")).On("Artist B B Title", gated("https://img/b.jpg"));

        var result = await CreateSut().GetAlbumArtUrlsAsync(
            [TrackIdentity.Create("A Title", "Artist A"), TrackIdentity.Create("B Title", "Artist B")]);

        result.Should().Equal("https://img/a.jpg", "https://img/b.jpg");
        Warnings.Should().BeEmpty("both requests were in flight at the same time");
    }

    // ── URL construction ─────────────────────────────────────────────────────

    [Fact]
    public async Task Url_TrimsBaseUrl_EscapesQuery_AddsLimit_AndHasNoApiKey()
    {
        _settings.Set(AppSettingKeys.DeezerBaseUrl, "  https://deezer.example.test/search/album//  ");
        _handler.OnJson("Simon & Garfunkel Rock & Roll", Cover("https://img/x.jpg"));

        await LookUpAsync(TrackIdentity.Create("Rock & Roll", "Simon & Garfunkel"));

        var uri = _handler.Requests.Single();
        uri.OriginalString.Should().Be(
            "https://deezer.example.test/search/album?q=Simon%20%26%20Garfunkel%20Rock%20%26%20Roll&limit=3");
        uri.OriginalString.Should().NotContain("api_key").And.NotContain("/?");
    }

    [Fact]
    public async Task MissingSetting_UsesDefaultDeezerBaseUrl()
    {
        var settings = new FakeSettingsReader();
        _handler.OnJson(TitleQuery, Cover("https://img/x.jpg"));

        await CreateSut(settings).GetAlbumArtUrlsAsync([NoAlbum]);

        _handler.Requests.Single().OriginalString.Should()
            .Be("https://api.deezer.com/search/album?q=Miles%20Davis%20So%20What&limit=3");
        settings.StringReads.Should().Equal((AppSettingKeys.DeezerBaseUrl, SettingDefaults.All[AppSettingKeys.DeezerBaseUrl]));
    }

    // ── query & fallback order ───────────────────────────────────────────────

    [Fact]
    public async Task AlbumHit_IssuesSingleAlbumRequest()
    {
        _handler.OnJson(AlbumQuery, Cover("https://img/album.jpg"));

        (await LookUpAsync(KindOfBlue)).Should().Be("https://img/album.jpg");

        _handler.Queries.Should().Equal(AlbumQuery);
    }

    [Theory]
    [InlineData("empty-data")]
    [InlineData("no-covers")]
    [InlineData("non-2xx")]
    [InlineData("exception")]
    [InlineData("malformed-json")]
    public async Task AlbumMiss_FallsBackToTitleQuery(string scenario)
    {
        _handler.On(AlbumQuery, scenario switch
        {
            "empty-data" => _ => Task.FromResult(DeezerStubHandler.Json("""{ "data": [] }""")),
            "no-covers" => _ => Task.FromResult(DeezerStubHandler.Json("""{ "data": [ { "title": "Kind of Blue" } ] }""")),
            "non-2xx" => _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)),
            "exception" => _ => Task.FromException<HttpResponseMessage>(new HttpRequestException("boom")),
            _ => _ => Task.FromResult(DeezerStubHandler.Json("{ not json")),
        });
        _handler.OnJson(TitleQuery, Cover("https://img/title.jpg"));

        (await LookUpAsync(KindOfBlue)).Should().Be("https://img/title.jpg");

        _handler.Queries.Should().Equal(AlbumQuery, TitleQuery);
    }

    [Fact]
    public async Task AlbumNull_IssuesSingleTitleRequest()
    {
        _handler.OnJson(TitleQuery, """{ "data": [] }""");

        (await LookUpAsync(NoAlbum)).Should().BeNull();

        _handler.Queries.Should().Equal(TitleQuery);
    }

    // ── JSON shapes ──────────────────────────────────────────────────────────

    [Theory]
    // root / data shape
    [InlineData("[]", null)]
    [InlineData("\"text\"", null)]
    [InlineData("null", null)]
    [InlineData("""{ "error": { "type": "Exception", "message": "Quota limit exceeded", "code": 4 } }""", null)]
    [InlineData("""{ "total": 0 }""", null)]
    [InlineData("""{ "data": {} }""", null)]
    [InlineData("""{ "data": [] }""", null)]
    // item selection
    [InlineData("""{ "data": [ 1, "x", { "artist": { "name": "Miles Davis" }, "cover_big": "https://m" } ] }""", "https://m")]
    [InlineData("""{ "data": [ { "cover_big": "https://first" }, { "artist": { "name": "  miles DAVIS " }, "cover_big": "https://m" } ] }""", "https://m")]
    [InlineData("""{ "data": [ { "artist": "Miles Davis", "cover_big": "https://first" }, { "artist": { "name": "Miles Davis" }, "cover_big": "https://m" } ] }""", "https://m")]
    [InlineData("""{ "data": [ { "artist": { "id": 1 }, "cover_big": "https://first" }, { "artist": { "name": "Miles Davis" }, "cover_big": "https://m" } ] }""", "https://m")]
    [InlineData("""{ "data": [ { "artist": { "name": 42 }, "cover_big": "https://first" }, { "artist": { "name": "Miles Davis" }, "cover_big": "https://m" } ] }""", "https://m")]
    [InlineData("""{ "data": [ { "artist": { "name": "John Coltrane" }, "cover_big": "https://first" }, { "artist": { "name": "Bill Evans" }, "cover_big": "https://second" } ] }""", "https://first")]
    [InlineData("""{ "data": [ "x", { "artist": { "name": "Bill Evans" }, "cover_big": "https://second" } ] }""", null)]
    // image selection
    [InlineData("""{ "data": [ { "cover_big": "https://big", "cover_xl": "https://xl" } ] }""", "https://big")]
    [InlineData("""{ "data": [ { "cover_xl": "https://xl" } ] }""", "https://xl")]
    [InlineData("""{ "data": [ { "cover_big": null, "cover_xl": "https://xl" } ] }""", "https://xl")]
    [InlineData("""{ "data": [ { "cover_big": "   ", "cover_xl": "https://xl" } ] }""", "https://xl")]
    [InlineData("""{ "data": [ { "cover_big": 5, "cover_xl": "https://xl" } ] }""", "https://xl")]
    [InlineData("""{ "data": [ { "cover_big": null, "cover_xl": "  " } ] }""", null)]
    [InlineData("""{ "data": [ { "cover_big": "", "cover_xl": 7 } ] }""", null)]
    [InlineData("""{ "data": [ { "cover_xl": null } ] }""", null)]
    [InlineData("""{ "data": [ {} ] }""", null)]
    [InlineData("""{ "data": [ { "cover_big": "  https://big  " } ] }""", "https://big")]
    [InlineData("""{ "data": [ { "cover_big": " ", "cover_xl": "  https://xl  " } ] }""", "https://xl")]
    public async Task JsonShapes_SelectItemAndImage(string json, string? expected)
    {
        _handler.OnJson(TitleQuery, json);

        (await LookUpAsync(NoAlbum)).Should().Be(expected);
    }

    // ── hardening & degradation ──────────────────────────────────────────────

    [Fact]
    public async Task Non2xx_ReturnsNull_AndWarnsWithStatus_WithoutBody()
    {
        _handler.On(TitleQuery, _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent("SECRET-RESPONSE-BODY"),
        }));

        (await LookUpAsync(NoAlbum)).Should().BeNull();

        Warnings.Should().ContainSingle().Which.Should().Contain("503");
        _logger.AllText.Should().NotContain("SECRET-RESPONSE-BODY");
    }

    [Fact]
    public async Task HttpRequestException_ReturnsNull_AndWarns()
    {
        _handler.On(TitleQuery, _ => Task.FromException<HttpResponseMessage>(new HttpRequestException("connection refused")));

        (await LookUpAsync(NoAlbum)).Should().BeNull();

        Warnings.Should().ContainSingle().Which.Should().Contain(nameof(HttpRequestException));
    }

    [Fact]
    public async Task MalformedJson_ReturnsNull_AndWarns_WithoutBody()
    {
        _handler.OnJson(TitleQuery, "{ SECRET-RESPONSE-BODY");

        (await LookUpAsync(NoAlbum)).Should().BeNull();

        Warnings.Should().ContainSingle();
        _logger.AllText.Should().NotContain("SECRET-RESPONSE-BODY");
    }

    [Fact]
    public async Task InternalTimeout_TaskCanceledWithoutCallerCancellation_ReturnsNull_AndWarns()
    {
        _handler.On(TitleQuery, _ => Task.FromException<HttpResponseMessage>(
            new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout")));

        (await LookUpAsync(NoAlbum)).Should().BeNull();

        Warnings.Should().ContainSingle().Which.Should().Contain(nameof(TaskCanceledException));
    }

    [Fact]
    public async Task RealHttpClientTimeout_ReturnsNull_AndWarns()
    {
        _handler.On(TitleQuery, async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("unreachable");
        });
        var sut = CreateSut(client: new HttpClient(_handler) { Timeout = TimeSpan.FromMilliseconds(50) });

        (await sut.GetAlbumArtUrlsAsync([NoAlbum])).Should().ContainSingle().Which.Should().BeNull();

        Warnings.Should().ContainSingle();
    }

    [Fact]
    public async Task OversizedPayload_ReturnsNull_AndWarns()
    {
        _handler.OnJson(TitleQuery, Cover("https://img/" + new string('x', 512) + ".jpg"));
        var sut = CreateSut(client: new HttpClient(_handler) { MaxResponseContentBufferSize = 64 });

        (await sut.GetAlbumArtUrlsAsync([NoAlbum])).Should().ContainSingle().Which.Should().BeNull();

        Warnings.Should().ContainSingle();
    }

    [Fact]
    public async Task CallerCancellation_Propagates_AndCachesNothing()
    {
        using var cts = new CancellationTokenSource();
        _handler.On(TitleQuery, ct =>
        {
            cts.Cancel();
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        });

        var act = () => CreateSut().GetAlbumArtUrlsAsync([NoAlbum], cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _cache.TryGet(NoAlbum, out _).Should().BeFalse();
        Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task CallerCancellation_DuringAlbumLookup_SkipsTitleFallback_AndCachesNothing()
    {
        using var cts = new CancellationTokenSource();
        _handler.On(AlbumQuery, ct =>
        {
            cts.Cancel();
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        });
        _handler.OnJson(TitleQuery, Cover("https://img/title.jpg"));

        var act = () => CreateSut().GetAlbumArtUrlsAsync([KindOfBlue], cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _handler.Queries.Should().Equal(AlbumQuery);
        _cache.TryGet(KindOfBlue, out _).Should().BeFalse();
        Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task CallerCancellation_AfterNonCancellationFailure_CachesNothing()
    {
        using var cts = new CancellationTokenSource();
        _handler.On(TitleQuery, _ =>
        {
            cts.Cancel();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        });

        var act = () => CreateSut().GetAlbumArtUrlsAsync([NoAlbum], cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _cache.TryGet(NoAlbum, out _).Should().BeFalse();
    }

    // ── caching ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Hit_IsCached_CaseInsensitively_IgnoringAlbum_AcrossGatewayInstances()
    {
        _handler.OnJson(AlbumQuery, Cover("https://img/album.jpg"));

        var first = await CreateSut().GetAlbumArtUrlsAsync([KindOfBlue]);
        var second = await CreateSut().GetAlbumArtUrlsAsync([TrackIdentity.Create("SO WHAT", "miles davis", "Other Album")]);

        first.Should().Equal("https://img/album.jpg");
        second.Should().Equal("https://img/album.jpg");
        _handler.Requests.Should().ContainSingle("the second gateway instance shares the Singleton cache");
    }

    [Fact]
    public async Task NullResult_IsCachedToo()
    {
        _handler.OnJson(TitleQuery, """{ "data": [] }""");

        (await LookUpAsync(NoAlbum)).Should().BeNull();
        (await LookUpAsync(NoAlbum)).Should().BeNull();

        _handler.Requests.Should().ContainSingle();
        _cache.TryGet(TrackIdentity.Create("so what", "MILES DAVIS"), out var cached).Should().BeTrue();
        cached.Should().BeNull();
    }

    [Fact]
    public async Task DegradedFailure_IsCachedAsNull()
    {
        _handler.On(TitleQuery, _ => Task.FromException<HttpResponseMessage>(new HttpRequestException("boom")));

        await LookUpAsync(NoAlbum);
        await LookUpAsync(NoAlbum);

        _handler.Requests.Should().ContainSingle();
    }
}

/// <summary>
/// Thread-safe stub handler routing by the decoded <c>q</c> query value; records every request URI.
/// Unrouted queries fail the request (which the gateway degrades to <see langword="null"/>).
/// </summary>
internal sealed class DeezerStubHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<CancellationToken, Task<HttpResponseMessage>>> _routes = [];
    private readonly System.Collections.Concurrent.ConcurrentQueue<Uri> _requests = new();

    public IReadOnlyList<Uri> Requests => [.. _requests];

    public IReadOnlyList<string> Queries => [.. _requests.Select(QueryOf)];

    public static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public DeezerStubHandler On(string query, Func<CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _routes[query] = responder;
        return this;
    }

    public DeezerStubHandler OnJson(string query, string body) => On(query, _ => Task.FromResult(Json(body)));

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _requests.Enqueue(request.RequestUri!);
        return _routes.TryGetValue(QueryOf(request.RequestUri!), out var responder)
            ? responder(cancellationToken)
            : throw new InvalidOperationException($"Unrouted request {request.RequestUri}");
    }

    private static string QueryOf(Uri uri) =>
        Uri.UnescapeDataString(uri.Query.TrimStart('?').Split('&').Single(p => p.StartsWith("q=", StringComparison.Ordinal))[2..]);
}
