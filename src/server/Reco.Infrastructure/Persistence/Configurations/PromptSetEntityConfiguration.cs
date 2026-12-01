using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

internal sealed class PromptSetEntityConfiguration : IEntityTypeConfiguration<PromptSetEntity>
{
    public void Configure(EntityTypeBuilder<PromptSetEntity> e)
    {
        e.ToTable("prompt_sets");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.Name).HasColumnName("name").IsRequired();
        e.Property(x => x.UseSession).HasColumnName("use_session").IsRequired().HasDefaultValue(1);
        e.Property(x => x.RecommendationPrompt).HasColumnName("recommendation_prompt").IsRequired();
        e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        e.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
        e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("idx_ps_name");
    }
}
