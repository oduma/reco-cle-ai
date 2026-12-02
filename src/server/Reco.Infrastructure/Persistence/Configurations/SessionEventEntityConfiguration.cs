using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence.Configurations;

internal sealed class SessionEventEntityConfiguration : IEntityTypeConfiguration<SessionEventEntity>
{
    public void Configure(EntityTypeBuilder<SessionEventEntity> e)
    {
        e.ToTable("session_events");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.EventType).HasColumnName("event_type").IsRequired();
        e.Property(x => x.Timestamp).HasColumnName("timestamp").IsRequired();
        e.Property(x => x.UserLabel).HasColumnName("user_label").IsRequired().HasDefaultValue("me");
        e.Property(x => x.Content).HasColumnName("content");
        e.Property(x => x.Artist).HasColumnName("artist");
        e.Property(x => x.Album).HasColumnName("album");
        e.Property(x => x.Title).HasColumnName("title");
        e.Property(x => x.DurationSeconds).HasColumnName("duration_seconds");
        e.Property(x => x.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValue(1);
        e.Property(x => x.ConversationBlock).HasColumnName("conversation_block");
        e.Property(x => x.Mood).HasColumnName("mood");
        e.Property(x => x.PromptSetName).HasColumnName("prompt_set_name").IsRequired().HasDefaultValue("Default");
        e.Property(x => x.ChatMode).HasColumnName("chat_mode");
        e.HasIndex(x => x.IsActive).HasDatabaseName("idx_se_is_active");
        e.HasIndex(x => x.ConversationBlock).HasDatabaseName("idx_se_conversation_block");
    }
}
