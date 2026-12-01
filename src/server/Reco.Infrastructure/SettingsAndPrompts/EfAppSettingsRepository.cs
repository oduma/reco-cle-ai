using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.Common;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.SettingsAndPrompts;

/// <summary>
/// EF Core implementation of <see cref="IAppSettingsRepository"/> over <c>app_settings</c> and
/// <c>app_setting_defaults</c>. Writes are only staged on the scoped <see cref="AppDbContext"/>;
/// <see cref="IUnitOfWork"/> commits them.
/// </summary>
/// <remarks>
/// Keys match case-insensitively: queries use SQLite <c>NOCASE</c> and the change tracker is searched
/// first (ordinal, ignoring case) so repeated writes of one key within a unit of work reuse the same
/// tracked entity instead of colliding in EF Core's identity map. A stored key keeps its original spelling.
/// </remarks>
internal sealed class EfAppSettingsRepository : IAppSettingsRepository
{
    private const string NoCase = "NOCASE";

    private readonly AppDbContext _dbContext;
    private readonly IDateTimeProvider _clock;

    public EfAppSettingsRepository(AppDbContext dbContext, IDateTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(clock);
        _dbContext = dbContext;
        _clock = clock;
    }

    public async Task<AppSetting?> GetAsync(SettingKey key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        var entity = await _dbContext.AppSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => EF.Functions.Collate(s.Key, NoCase) == key.Value, cancellationToken);
        return entity is null ? null : ToDomain(entity);
    }

    public async Task<IReadOnlyList<AppSetting>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _dbContext.AppSettings
            .AsNoTracking()
            .OrderBy(s => s.Key)
            .ToListAsync(cancellationToken);
        return entities.ConvertAll(ToDomain);
    }

    public async Task UpsertAsync(AppSetting setting, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setting);
        var entry = await FindSettingForWriteAsync(setting.Key, cancellationToken);
        Stage(entry, setting.Key, setting.Value, setting.UpdatedAt);
    }

    public async Task DeleteAsync(SettingKey key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        var entry = await FindSettingForWriteAsync(key, cancellationToken);
        if (entry is not null)
        {
            // Removing an Added entity simply detaches it; removing a Deleted one is idempotent.
            _dbContext.AppSettings.Remove(entry.Entity);
        }
    }

    public async Task SeedDefaultsAsync(IReadOnlyDictionary<SettingKey, string> defaults, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        var now = _clock.UtcNow;
        foreach (var (key, value) in defaults)
        {
            var entry = await FindSettingForWriteAsync(key, cancellationToken);
            if (entry is null || entry.State == EntityState.Deleted)
            {
                // Missing (or pending deletion in this unit of work): the default fills the gap.
                Stage(entry, key, value, now);
            }
        }
    }

    public async Task WriteDefaultsAsync(IReadOnlyDictionary<SettingKey, string> defaults, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        var updatedAt = PersistedTimestamp.Format(_clock.UtcNow);
        foreach (var (key, value) in defaults)
        {
            var entity = _dbContext.ChangeTracker.Entries<AppSettingDefaultEntity>()
                    .Select(e => e.Entity)
                    .FirstOrDefault(e => Matches(e.Key, key))
                ?? await _dbContext.AppSettingDefaults
                    .FirstOrDefaultAsync(d => EF.Functions.Collate(d.Key, NoCase) == key.Value, cancellationToken);

            if (entity is null)
            {
                _dbContext.AppSettingDefaults.Add(new AppSettingDefaultEntity { Key = key.Value, Value = value, UpdatedAt = updatedAt });
                continue;
            }

            entity.Value = value;
            entity.UpdatedAt = updatedAt;
        }
    }

    public async Task<IReadOnlyDictionary<SettingKey, string>> GetDefaultsAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _dbContext.AppSettingDefaults.AsNoTracking().ToListAsync(cancellationToken);
        var defaults = new Dictionary<SettingKey, string>(entities.Count);
        foreach (var entity in entities)
        {
            // Indexer (not Add) so legacy rows differing only by key casing cannot throw.
            defaults[SettingKey.Create(entity.Key)] = entity.Value;
        }

        return defaults;
    }

    private static AppSetting ToDomain(AppSettingEntity entity) =>
        AppSetting.Create(SettingKey.Create(entity.Key), entity.Value, PersistedTimestamp.Parse(entity.UpdatedAt));

    private static bool Matches(string storedKey, SettingKey key) =>
        string.Equals(storedKey, key.Value, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the tracked entry for <paramref name="key"/> (in any state, including Deleted), otherwise the
    /// stored row (now tracked), otherwise <see langword="null"/>.
    /// </summary>
    private async Task<EntityEntry<AppSettingEntity>?> FindSettingForWriteAsync(SettingKey key, CancellationToken cancellationToken)
    {
        var tracked = _dbContext.ChangeTracker.Entries<AppSettingEntity>().FirstOrDefault(e => Matches(e.Entity.Key, key));
        if (tracked is not null)
        {
            return tracked;
        }

        var stored = await _dbContext.AppSettings
            .FirstOrDefaultAsync(s => EF.Functions.Collate(s.Key, NoCase) == key.Value, cancellationToken);
        return stored is null ? null : _dbContext.Entry(stored);
    }

    /// <summary>Stages a write: inserts when there is no entry, otherwise updates it (reviving a pending delete).</summary>
    private void Stage(EntityEntry<AppSettingEntity>? entry, SettingKey key, string value, DateTimeOffset updatedAt)
    {
        var timestamp = PersistedTimestamp.Format(updatedAt);
        if (entry is null)
        {
            _dbContext.AppSettings.Add(new AppSettingEntity { Key = key.Value, Value = value, UpdatedAt = timestamp });
            return;
        }

        entry.Entity.Value = value;
        entry.Entity.UpdatedAt = timestamp;
        if (entry.State == EntityState.Deleted)
        {
            entry.State = EntityState.Modified;
        }
    }
}
