using ConCal.Llm.Resilience;

namespace ConCal.Tests.Llm.TestSupport;

/// <summary>Deterministic <see cref="IJitterSource"/> that always returns the same value and counts calls.</summary>
internal sealed class FixedJitterSource(double value) : IJitterSource
{
    private int _calls;

    public int Calls => Volatile.Read(ref _calls);

    public double NextDouble()
    {
        Interlocked.Increment(ref _calls);
        return value;
    }
}
