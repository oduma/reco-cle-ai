namespace ConCal.Tests.Persistence.TestSupport;

/// <summary>
/// Serialises every real-SQLite test class. <c>SqliteConnection.ClearAllPools()</c> is process-wide, so a fixture
/// tearing down in one class could otherwise close (and checkpoint) a pooled connection another class relies on.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SqliteTestCollection
{
    public const string Name = "Real SQLite files";
}
