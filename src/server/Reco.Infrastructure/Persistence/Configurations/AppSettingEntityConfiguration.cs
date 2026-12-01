using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

internal sealed class AppSettingEntityConfiguration : IEntityTypeConfiguration<AppSettingEntity>
{
    public void Configure(EntityTypeBuilder<AppSettingEntity> e)
    {
        e.ToTable("app_settings");
        e.HasKey(x => x.Key);
        e.Property(x => x.Key).HasColumnName("key");
        e.Property(x => x.Value).HasColumnName("value").IsRequired();
        e.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
