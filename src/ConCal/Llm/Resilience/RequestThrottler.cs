using ConCal.Configuration;
using Microsoft.Extensions.Options;

namespace ConCal.Llm.Resilience;

/// <summary>Thread-safe minimum spacing between outbound LLM dispatches (Epic #96 FR-7.5).</summary>
/// <remarks>
/// A single-slot semaphore guards the next allowed dispatch time. A caller waits for its slot while holding the lock,
/// so slot reservation is serialized and concurrent callers dispatch at strictly increasing, evenly spaced times. A
/// caller cancelled while queued or waiting never reserves a slot.
/// </remarks>
internal sealed class RequestThrottler(IOptions<ConCalOptions> options, TimeProvider timeProvider)
{
    private readonly TimeSpan _minDelay = TimeSpan.FromMilliseconds(options.Value.Llm.MinDelayBetweenRequestsMs);
    private readonly SemaphoreSlim _lock = new(1, 1);
    private DateTimeOffset _nextAllowedUtc = DateTimeOffset.MinValue;

    /// <summary>Waits until the next dispatch slot and reserves it.</summary>
    /// <remarks>Completes synchronously when the slot is already open, and immediately when throttling is disabled.</remarks>
    public ValueTask WaitAsync(CancellationToken ct) =>
        _minDelay <= TimeSpan.Zero ? ValueTask.CompletedTask : new ValueTask(ReserveSlotAsync(ct));

    private async Task ReserveSlotAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var wait = _nextAllowedUtc - timeProvider.GetUtcNow();
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, timeProvider, ct).ConfigureAwait(false);
            }

            _nextAllowedUtc = timeProvider.GetUtcNow() + _minDelay;
        }
        finally
        {
            _lock.Release();
        }
    }
}
