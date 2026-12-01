using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

internal sealed class SessionStateEntityConfiguration : IEntityTypeConfiguration<SessionStateEntity>
{
    public void Configure(EntityTypeBuilder<SessionStateEntity> e)
    {
        e.ToTable("session_state");
        e.HasKey(x => x.Key);
        e.Property(x => x.Key).HasColumnName("key");
        e.Property(x => x.Value).HasColumnName("value");
    }
}
