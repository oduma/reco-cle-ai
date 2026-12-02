// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #89, Epic #83 AC-8 integration half):
//
//   With the REAL composition root (AddInfrastructure) over a temp-file SQLite AppDbContext with all
//   migrations applied — real EfAppSettingsRepository + AppSettingsReader (scoped DbContext), Singleton
//   AlbumArtCache, typed-client DeezerAlbumArtGateway and scoped TrackEnricher — enriching a batch of
//   ≥ 8 uncached tracks through TrackEnricher.AddAlbumArtAsync:
//     * completes with no concurrent-DbContext InvalidOperationException, although every HTTP request
//       is in flight at the same time (gated stub primary handler);
//     * returns results in input order even though responses complete in reverse order;
//     * honours a DEEZER_BASE_URL override stored in app_settings in every request URL;
//     * reads app_settings exactly once for the whole batch.
//
//   Why the settings read must happen once, before the fan-out (do NOT "simplify" it into LookUpAsync):
//   AppSettingsReader → EfAppSettingsRepository → the request-scoped AppDbContext, which is not
//   thread-safe. Reading the base URL per task would start a second query on the same context while
//   another is still running and EF Core throws
//     InvalidOperationException: "A second operation was started on this context instance before a
//     previous operation completed..."
//   Microsoft.Data.Sqlite executes "async" commands synchronously, which can mask that overlap, so
//   YieldingCommandInterceptor below makes every command genuinely asynchronous; with it, concurrent
//   reads on one scoped context fail deterministically (verified while writing this test by issuing
//   8 parallel IAppSettingsReader.GetStringAsync calls in a single scope — every run threw the error
//   above), which is what turns this test into a real regression guard.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class DeezerAlbumArtGatewayIntegrationTests : SqliteTestDatabase
{
    private const int TrackCount = 10;
    private const string StoredOverride = "  https://deezer-override.example.test/search/album/  ";
    private const string ExpectedEndpoint = "https://deezer-override.example.test/search/album";

    private readonly YieldingCommandInterceptor _interceptor = new();

    private ServiceProvider BuildProvider(HttpMessageHandler primaryHandler)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["REASONIC_DB_PATH"] = DbPath })
            .Build();

        var services = new ServiceCollection().AddInfrastructure(configuration);
        services.AddLogging();
        services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(_interceptor));
        // Swap only the transport of the production-registered typed client (named after IAlbumArtGateway);
        // its Timeout / buffer cap / User-Agent configuration and the factory's handler pipeline stay real.
        services.AddHttpClient(nameof(IAlbumArtGateway))
            .ConfigurePrimaryHttpMessageHandler(() => primaryHandler);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static async Task StoreBaseUrlOverrideAsync(IServiceProvider root)
    {
        using var scope = root.CreateScope();
        var key = SettingKey.Create(AppSettingKeys.DeezerBaseUrl);
        await scope.ServiceProvider.GetRequiredService<IAppSettingsRepository>()
            .UpsertAsync(AppSetting.Create(key, StoredOverride, DateTimeOffset.UtcNow));
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
    }

    private static IReadOnlyList<EnrichedTrack> Batch() =>
    [
        .. Enumerable.Range(0, TrackCount).Select(i => new EnrichedTrack(
            $"Title {i}", $"Artist {i}", i % 2 == 0 ? $"Album {i}" : null,
            InLocalLibrary: false, FilePath: null, DurationSeconds: null, AlbumArtUrl: null)),
    ];

    /// <summary>The query the gateway sends first for track <paramref name="i"/> (album query when known).</summary>
    private static string FirstQueryOf(int i) => i % 2 == 0 ? $"Artist {i} Album {i}" : $"Artist {i} Title {i}";

    [Fact]
    public async Task BatchEnrichment_WithRealScopedDbContext_IsConcurrencySafe_Ordered_AndHonoursStoredBaseUrl()
    {
        var handler = new GatedDeezerHandler(expectedConcurrentRequests: TrackCount);
        await using var provider = BuildProvider(handler);
        await StoreBaseUrlOverrideAsync(provider);
        _interceptor.ResetCounts();

        IReadOnlyList<EnrichedTrack> enriched;
        using (var scope = provider.CreateScope())
        {
            var enricher = scope.ServiceProvider.GetRequiredService<TrackEnricher>();

            var act = () => enricher.AddAlbumArtAsync(Batch());

            enriched = (await act.Should().NotThrowAsync("the scoped DbContext is only touched once, before the fan-out"))
                .Subject;
        }

        // Every lookup was in flight simultaneously (the gate only opens once all of them arrived).
        handler.MaxConcurrency.Should().Be(TrackCount);

        // Results come back in input order although responses completed in reverse order.
        enriched.Select(t => t.Title).Should().Equal(Batch().Select(t => t.Title));
        enriched.Select(t => t.AlbumArtUrl).Should().Equal(
            Enumerable.Range(0, TrackCount).Select(i => GatedDeezerHandler.CoverFor(FirstQueryOf(i))));
        handler.CompletionOrder.Should().NotEqual(handler.ArrivalOrder, "responses were released in reverse order");

        // The stored DEEZER_BASE_URL override (trimmed) is honoured in every request URL.
        handler.Requests.Should().HaveCount(TrackCount);
        handler.Requests.Should().OnlyContain(uri =>
            uri.GetLeftPart(UriPartial.Path) == ExpectedEndpoint
            && uri.Query.EndsWith("&limit=3", StringComparison.Ordinal));
        handler.Queries.Should().BeEquivalentTo(Enumerable.Range(0, TrackCount).Select(FirstQueryOf));

        // The whole batch read app_settings exactly once (AddAlbumArtAsync reads no other setting).
        _interceptor.AppSettingsReads.Should().Be(1);
    }

    [Fact]
    public async Task SecondBatch_InANewScope_IsServedFromTheSingletonCache_WithoutDbOrHttp()
    {
        var handler = new GatedDeezerHandler(expectedConcurrentRequests: TrackCount);
        await using var provider = BuildProvider(handler);
        await StoreBaseUrlOverrideAsync(provider);

        using (var scope = provider.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TrackEnricher>().AddAlbumArtAsync(Batch());
        }

        _interceptor.ResetCounts();
        IReadOnlyList<EnrichedTrack> second;
        using (var scope = provider.CreateScope())
        {
            second = await scope.ServiceProvider.GetRequiredService<TrackEnricher>().AddAlbumArtAsync(Batch());
        }

        second.Select(t => t.AlbumArtUrl).Should().Equal(
            Enumerable.Range(0, TrackCount).Select(i => GatedDeezerHandler.CoverFor(FirstQueryOf(i))));
        handler.Requests.Should().HaveCount(TrackCount, "the second batch made no HTTP calls");
        _interceptor.AppSettingsReads.Should().Be(0, "an all-cached batch never reads settings");
    }

    /// <summary>
    /// Makes every EF Core reader command yield before executing so concurrent use of one
    /// <see cref="AppDbContext"/> is detected deterministically, and counts <c>app_settings</c> reads.
    /// </summary>
    private sealed class YieldingCommandInterceptor : DbCommandInterceptor
    {
        private int _appSettingsReads;

        public int AppSettingsReads => Volatile.Read(ref _appSettingsReads);

        public void ResetCounts() => Interlocked.Exchange(ref _appSettingsReads, 0);

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("\"app_settings\"", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref _appSettingsReads);
            }

            await Task.Delay(10, cancellationToken);
            return result;
        }
    }

    /// <summary>
    /// Holds every request until <c>expectedConcurrentRequests</c> are in flight, then releases them in
    /// reverse arrival order (staggered), answering each with a cover URL derived from its query.
    /// </summary>
    private sealed class GatedDeezerHandler(int expectedConcurrentRequests) : HttpMessageHandler
    {
        private readonly TaskCompletionSource _allArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ConcurrentQueue<Uri> _requests = new();
        private readonly ConcurrentQueue<string> _arrivals = new();
        private readonly ConcurrentQueue<string> _completions = new();
        private int _inFlight;
        private int _maxConcurrency;
        private int _arrivalIndex;

        public IReadOnlyList<Uri> Requests => [.. _requests];

        public IReadOnlyList<string> Queries => [.. _requests.Select(QueryOf)];

        public IReadOnlyList<string> ArrivalOrder => [.. _arrivals];

        public IReadOnlyList<string> CompletionOrder => [.. _completions];

        public int MaxConcurrency => Volatile.Read(ref _maxConcurrency);

        public static string CoverFor(string query) => $"https://img.example.test/{Uri.EscapeDataString(query)}.jpg";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var query = QueryOf(request.RequestUri!);
            _requests.Enqueue(request.RequestUri!);
            _arrivals.Enqueue(query);
            var arrival = Interlocked.Increment(ref _arrivalIndex);

            var inFlight = Interlocked.Increment(ref _inFlight);
            InterlockedMax(ref _maxConcurrency, inFlight);
            if (inFlight == expectedConcurrentRequests)
            {
                _allArrived.TrySetResult();
            }

            try
            {
                // Fails the lookup (→ null art → assertion failure) if the requests never overlap.
                await _allArrived.Task.WaitAsync(TimeSpan.FromSeconds(4), cancellationToken);
                // Later arrivals finish first, so completion order differs from input order.
                await Task.Delay((expectedConcurrentRequests - arrival + 1) * 15, cancellationToken);
            }
            finally
            {
                Interlocked.Decrement(ref _inFlight);
            }

            _completions.Enqueue(query);
            var body = $$"""{ "data": [ { "artist": { "name": "x" }, "cover_big": "{{CoverFor(query)}}" } ] }""";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        private static void InterlockedMax(ref int target, int value)
        {
            int current;
            while (value > (current = Volatile.Read(ref target))
                   && Interlocked.CompareExchange(ref target, value, current) != current)
            {
            }
        }

        private static string QueryOf(Uri uri) =>
            Uri.UnescapeDataString(uri.Query.TrimStart('?').Split('&').Single(p => p.StartsWith("q=", StringComparison.Ordinal))[2..]);
    }
}
