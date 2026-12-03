using ConCal.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConCal.Persistence.Configurations;

/// <summary>
/// Maps <c>song_artist_connections</c>: exactly eight NOT NULL columns, a composite primary key
/// <c>(file_path, artist_rank_order)</c> with no surrogate id, and three named lookup indexes.
/// </summary>
internal sealed class SongArtistConnectionEntityConfiguration : IEntityTypeConfiguration<SongArtistConnectionEntity>
{
    public void Configure(EntityTypeBuilder<SongArtistConnectionEntity> builder)
    {
        builder.ToTable("song_artist_connections");
        builder.HasKey(x => new { x.FilePath, x.ArtistRankOrder });

        builder.Property(x => x.Title).HasColumnName("title").IsRequired();
        builder.Property(x => x.FilePath).HasColumnName("file_path").IsRequired();
        builder.Property(x => x.DirectoryPath).HasColumnName("directory_path").IsRequired();
        builder.Property(x => x.Album).HasColumnName("album").IsRequired();
        builder.Property(x => x.IsCollection).HasColumnName("is_collection").IsRequired();
        builder.Property(x => x.ArtistName).HasColumnName("artist_name").IsRequired();
        builder.Property(x => x.ArtistRankOrder).HasColumnName("artist_rank_order").IsRequired().ValueGeneratedNever();
        builder.Property(x => x.ArtistType).HasColumnName("artist_type").IsRequired();

        builder.HasIndex(x => x.FilePath).HasDatabaseName("idx_connections_file_path");
        builder.HasIndex(x => new { x.ArtistName, x.ArtistType }).HasDatabaseName("idx_connections_artist_type");
        builder.HasIndex(x => new { x.IsCollection, x.DirectoryPath, x.Album })
            .HasDatabaseName("idx_connections_collection");
    }
}
