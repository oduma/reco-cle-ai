using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the <c>app_setting_defaults</c> table created by raw SQL in migration
/// <c>20260508120000_Phase19_AppSettingDefaults</c>. The table is excluded from migrations so
/// that adding it to the model does not produce a pending model change or a new migration.
/// </summary>
internal sealed class AppSettingDefaultEntityConfiguration : IEntityTypeConfiguration<AppSettingDefaultEntity>
{
    public void Configure(EntityTypeBuilder<AppSettingDefaultEntity> e)
    {
        e.ToTable("app_setting_defaults", t => t.ExcludeFromMigrations());
        e.HasKey(x => x.Key);
        e.Property(x => x.Key).HasColumnName("key");
        e.Property(x => x.Value).HasColumnName("value").IsRequired();
        e.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
