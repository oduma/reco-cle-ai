using ConCal.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConCal.Persistence.Configurations;

/// <summary>Maps <c>album_curator_cache</c>.</summary>
internal sealed class AlbumCuratorCacheEntityConfiguration : IEntityTypeConfiguration<AlbumCuratorCacheEntity>
{
    public void Configure(EntityTypeBuilder<AlbumCuratorCacheEntity> builder)
    {
        builder.ToTable("album_curator_cache");
        builder.HasKey(x => x.AlbumKey);
        builder.Property(x => x.AlbumKey).HasColumnName("album_key").ValueGeneratedNever();
        builder.Property(x => x.RawAlbum).HasColumnName("raw_album").IsRequired();
        builder.Property(x => x.CuratorsJson).HasColumnName("curators_json").IsRequired();
    }
}
