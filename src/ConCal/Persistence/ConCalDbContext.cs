using ConCal.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Persistence;

/// <summary>EF Core context for the ConCal output database (<c>music_connections.db</c>).</summary>
internal sealed class ConCalDbContext(DbContextOptions<ConCalDbContext> options) : DbContext(options)
{
    public DbSet<ProcessingStatusEntity> ProcessingStatus => Set<ProcessingStatusEntity>();

    public DbSet<CreditDecompositionCacheEntity> CreditDecompositionCache => Set<CreditDecompositionCacheEntity>();

    public DbSet<AlbumCuratorCacheEntity> AlbumCuratorCache => Set<AlbumCuratorCacheEntity>();

    public DbSet<SongArtistConnectionEntity> SongArtistConnections => Set<SongArtistConnectionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConCalDbContext).Assembly);
    }
}
