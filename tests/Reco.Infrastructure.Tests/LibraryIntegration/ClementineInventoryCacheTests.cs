// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #53, Epic #3 FR-4.4) - ClementineInventoryCache (Singleton).
//
//   GetOrLoadAsync(path, loader, ct): returns the cached inventory when it was loaded from the same
//   path (ordinal comparison); otherwise loads under a SemaphoreSlim(1, 1) with a double check, so
//   concurrent first loads run the loader once. A failing loader caches nothing.
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class ClementineInventoryCacheTests
{
    private readonly ClementineInventoryCache _cache = new();
    private readonly List<string> _loads = [];

    private static IReadOnlyList<LocalTrackRecord> Inventory(string title) =>
        [LocalTrackRecord.Create(TrackIdentity.Create(title, "Artist"), null, null)];

    private Task<IReadOnlyList<LocalTrackRecord>> Loader(string path, CancellationToken cancellationToken)
    {
        _loads.Add(path);
        return Task.FromResult(Inventory(path));
    }

    [Fact]
    public async Task SamePath_IsLoadedOnce()
    {
        var first = await _cache.GetOrLoadAsync("a.db", Loader, CancellationToken.None);
        var second = await _cache.GetOrLoadAsync("a.db", Loader, CancellationToken.None);

        second.Should().BeSameAs(first);
        _loads.Should().Equal("a.db");
    }

    [Fact]
    public async Task DifferentPath_Reloads_AndPathsCompareOrdinally()
    {
        await _cache.GetOrLoadAsync("a.db", Loader, CancellationToken.None);
        var b = await _cache.GetOrLoadAsync("b.db", Loader, CancellationToken.None);
        var upperB = await _cache.GetOrLoadAsync("B.db", Loader, CancellationToken.None);

        b.Single().Track.Title.Should().Be("b.db");
        upperB.Single().Track.Title.Should().Be("B.db");
        _loads.Should().Equal("a.db", "b.db", "B.db");
    }

    [Fact]
    public async Task ConcurrentFirstLoads_RunTheLoaderOnce()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loaderCalls = 0;
        async Task<IReadOnlyList<LocalTrackRecord>> SlowLoader(string path, CancellationToken ct)
        {
            Interlocked.Increment(ref loaderCalls);
            await gate.Task;
            return Inventory(path);
        }

        var first = _cache.GetOrLoadAsync("a.db", SlowLoader, CancellationToken.None);
        var second = _cache.GetOrLoadAsync("a.db", SlowLoader, CancellationToken.None);
        second.IsCompleted.Should().BeFalse("the second caller waits on the lock");
        gate.SetResult();

        var results = await Task.WhenAll(first, second);

        results[1].Should().BeSameAs(results[0]);
        loaderCalls.Should().Be(1);
    }

    [Fact]
    public async Task WaiterForADifferentPath_LoadsItsOwnPath()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<IReadOnlyList<LocalTrackRecord>> SlowLoader(string path, CancellationToken ct)
        {
            await gate.Task;
            return Inventory(path);
        }

        var a = _cache.GetOrLoadAsync("a.db", SlowLoader, CancellationToken.None);
        var b = _cache.GetOrLoadAsync("b.db", SlowLoader, CancellationToken.None);
        gate.SetResult();

        (await a).Single().Track.Title.Should().Be("a.db");
        (await b).Single().Track.Title.Should().Be("b.db");
    }

    [Fact]
    public async Task FailingLoader_CachesNothing_AndReleasesTheLock()
    {
        var act = () => _cache.GetOrLoadAsync(
            "a.db", (_, _) => throw new FileNotFoundException("missing"), CancellationToken.None);

        await act.Should().ThrowAsync<FileNotFoundException>();

        (await _cache.GetOrLoadAsync("a.db", Loader, CancellationToken.None)).Should().ContainSingle();
        _loads.Should().Equal("a.db");
    }

    [Fact]
    public async Task CancelledWait_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => _cache.GetOrLoadAsync("a.db", Loader, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _loads.Should().BeEmpty();
    }
}
