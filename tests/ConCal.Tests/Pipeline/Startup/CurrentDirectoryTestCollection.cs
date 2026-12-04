namespace ConCal.Tests.Pipeline.Startup;

/// <summary>Serializes tests that change the process-wide <see cref="Environment.CurrentDirectory"/>.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class CurrentDirectoryTestCollection
{
    public const string Name = "Process current directory";
}
