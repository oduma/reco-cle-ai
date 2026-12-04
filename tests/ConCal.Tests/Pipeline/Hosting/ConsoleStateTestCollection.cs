namespace ConCal.Tests.Pipeline.Hosting;

/// <summary>Serializes tests that read or replace process-wide <see cref="Console"/> state (Out, Error, CancelKeyPress).</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleStateTestCollection
{
    public const string Name = "Process console state";
}
