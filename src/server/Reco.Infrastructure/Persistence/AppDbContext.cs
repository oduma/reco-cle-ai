using Microsoft.EntityFrameworkCore;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<SessionEventEntity>          SessionEvents         { get; set; } = null!;
    public DbSet<AppSettingEntity>            AppSettings           { get; set; } = null!;
    public DbSet<AppSettingDefaultEntity>     AppSettingDefaults    { get; set; } = null!;
    public DbSet<SessionStateEntity>          SessionState          { get; set; } = null!;
    public DbSet<DiaryEntryEntity>            DiaryEntries          { get; set; } = null!;
    public DbSet<RecommendationHistoryEntity> RecommendationHistory { get; set; } = null!;
    public DbSet<PromptSetEntity>             PromptSets            { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
