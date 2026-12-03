using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ConCal.Persistence;

/// <summary>
/// Used only by <c>dotnet ef migrations add</c> at design time; not registered in DI. Building the options
/// never opens a connection, so no database file is created.
/// </summary>
internal sealed class ConCalDbContextFactory : IDesignTimeDbContextFactory<ConCalDbContext>
{
    public ConCalDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ConCalDbContext>()
            .UseSqlite(
                "Data Source=music_connections.db",
                b => b.MigrationsAssembly(typeof(ConCalDbContext).Assembly.FullName))
            .Options;

        return new ConCalDbContext(options);
    }
}
