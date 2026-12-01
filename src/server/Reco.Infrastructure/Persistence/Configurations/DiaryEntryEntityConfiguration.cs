using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

internal sealed class DiaryEntryEntityConfiguration : IEntityTypeConfiguration<DiaryEntryEntity>
{
    public void Configure(EntityTypeBuilder<DiaryEntryEntity> e)
    {
        e.ToTable("diary_entries");
        e.HasKey(x => x.Date);
        e.Property(x => x.Date).HasColumnName("date");
        e.Property(x => x.Content).HasColumnName("content").IsRequired();
        e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
