using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

internal sealed class RecommendationHistoryEntityConfiguration : IEntityTypeConfiguration<RecommendationHistoryEntity>
{
    public void Configure(EntityTypeBuilder<RecommendationHistoryEntity> e)
    {
        e.ToTable("recommendation_history");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.Artist).HasColumnName("artist").IsRequired();
        e.Property(x => x.Title).HasColumnName("title").IsRequired();
        e.Property(x => x.Album).HasColumnName("album");
        e.Property(x => x.RecordedAt).HasColumnName("recorded_at").IsRequired();
        e.HasIndex(x => x.RecordedAt).HasDatabaseName("idx_rh_recorded_at");
    }
}
