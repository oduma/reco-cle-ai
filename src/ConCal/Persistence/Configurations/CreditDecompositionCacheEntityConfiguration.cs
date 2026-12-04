using ConCal.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConCal.Persistence.Configurations;

/// <summary>Maps <c>credit_decomposition_cache</c>.</summary>
internal sealed class CreditDecompositionCacheEntityConfiguration
    : IEntityTypeConfiguration<CreditDecompositionCacheEntity>
{
    public void Configure(EntityTypeBuilder<CreditDecompositionCacheEntity> builder)
    {
        builder.ToTable("credit_decomposition_cache");
        builder.HasKey(x => x.CreditKey);
        builder.Property(x => x.CreditKey).HasColumnName("credit_key").ValueGeneratedNever();
        builder.Property(x => x.RawCredit).HasColumnName("raw_credit").IsRequired();
        builder.Property(x => x.PrimaryArtistsJson).HasColumnName("primary_artists_json").IsRequired();
        builder.Property(x => x.FeaturedArtistsJson).HasColumnName("featured_artists_json").IsRequired();
    }
}
