using ConCal.Persistence;
using Microsoft.Data.Sqlite;

namespace ConCal.Tests.Persistence;

public sealed class OutputDbConnectionStringTests
{
    [Fact]
    public void Build_UsesReadWriteCreateModeAnd30SecondBusyTimeout()
    {
        var builder = new SqliteConnectionStringBuilder(OutputDbConnectionString.Build("/data/music_connections.db"));

        builder.Mode.Should().Be(SqliteOpenMode.ReadWriteCreate);
        builder.DefaultTimeout.Should().Be(30);
        builder.DataSource.Should().Be("/data/music_connections.db");
    }

    [Fact]
    public void Build_TrimsTheDataSource()
    {
        var builder = new SqliteConnectionStringBuilder(OutputDbConnectionString.Build("  ./out/music_connections.db \t"));

        builder.DataSource.Should().Be("./out/music_connections.db");
    }
}
