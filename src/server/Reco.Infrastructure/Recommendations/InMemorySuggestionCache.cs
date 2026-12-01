using System.Collections.Concurrent;
using Reco.Application.Common.Abstractions;
using Reco.Application.Recommendations.Abstractions;
using Reco.Domain.Recommendations;

namespace Reco.Infrastructure.Recommendations;

/// <summary>
/// Process-wide, thread-safe <see cref="ISuggestionCache"/> (Epic #3 FR-3.4), registered as a singleton.
/// Stores each track's expiry instant keyed by <see cref="TrackIdentity.CacheKey"/>, so matching ignores case,
/// punctuation, extra whitespace and album. Time comes from <see cref="IDateTimeProvider"/> only.
/// </summary>
internal sealed class InMemorySuggestionCache : ISuggestionCache
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _expiries = new(StringComparer.Ordinal);
    private readonly IDateTimeProvider _clock;

    public InMemorySuggestionCache(IDateTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
    }

    /// <summary>Gets the number of stored entries, including expired ones not yet evicted (diagnostics/tests).</summary>
    internal int Count => _expiries.Count;

    public bool WasRecentlySuggested(TrackIdentity track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (!_expiries.TryGetValue(track.CacheKey, out var expiresAt))
        {
            return false;
        }

        if (expiresAt > _clock.UtcNow)
        {
            return true;
        }

        // Expired: evict it, but only if no concurrent MarkAsSuggested refreshed it meanwhile.
        _expiries.TryRemove(KeyValuePair.Create(track.CacheKey, expiresAt));
        return false;
    }

    public void MarkAsSuggested(IEnumerable<TrackIdentity> tracks, TimeSpan timeToLive)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var now = _clock.UtcNow;

        foreach (var entry in _expiries)
        {
            if (entry.Value <= now)
            {
                // Value-conditional, so an entry refreshed concurrently survives.
                _expiries.TryRemove(entry);
            }
        }

        // A non-positive TTL expires at once: expiresAt == now never satisfies expiresAt > now.
        var expiresAt = now + TimeSpan.FromTicks(Math.Max(0, timeToLive.Ticks));
        foreach (var track in tracks)
        {
            _expiries[track.CacheKey] = expiresAt;
        }
    }
}
