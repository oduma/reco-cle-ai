namespace ConCal.Llm.Resilience;

/// <summary>Injectable source of jitter in <c>[0, 1)</c>, so retry delays stay deterministic under test.</summary>
internal interface IJitterSource
{
    /// <summary>Returns a value in <c>[0, 1)</c>.</summary>
    double NextDouble();
}
