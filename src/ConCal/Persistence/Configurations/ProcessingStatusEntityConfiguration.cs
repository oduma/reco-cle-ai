using ConCal.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConCal.Persistence.Configurations;

/// <summary>
/// Maps <c>processing_status</c>. <c>processed</c> is an <see cref="int"/> with a SQL default so EF does not
/// raise its bool-with-default sentinel warning; the store exposes 0/1 semantics.
/// </summary>
internal sealed class ProcessingStatusEntityConfiguration : IEntityTypeConfiguration<ProcessingStatusEntity>
{
    public void Configure(EntityTypeBuilder<ProcessingStatusEntity> builder)
    {
        builder.ToTable("processing_status");
        builder.HasKey(x => x.Filename);
        builder.Property(x => x.Filename).HasColumnName("filename").ValueGeneratedNever();
        builder.Property(x => x.Processed).HasColumnName("processed").IsRequired().HasDefaultValueSql("0");
    }
}
