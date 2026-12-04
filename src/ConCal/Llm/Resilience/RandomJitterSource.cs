namespace ConCal.Llm.Resilience;

/// <summary>Production jitter source over <see cref="Random.Shared"/>.</summary>
internal sealed class RandomJitterSource : IJitterSource
{
    /// <inheritdoc />
    public double NextDouble() => Random.Shared.NextDouble();
}
