using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.Common;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.SettingsAndPrompts;

/// <summary>
/// EF Core implementation of <see cref="IPromptSetRepository"/> over <c>prompt_sets</c>.
/// <see cref="AddAsync"/> flushes to obtain the SQLite autoincrement id; updates and deletes are
/// only staged and committed by <see cref="IUnitOfWork"/>.
/// </summary>
internal sealed class EfPromptSetRepository : IPromptSetRepository
{
    private readonly AppDbContext _dbContext;

    public EfPromptSetRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PromptSet>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _dbContext.PromptSets
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
        return entities.ConvertAll(ToDomain);
    }

    public async Task<PromptSet?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.PromptSets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return entity is null ? null : ToDomain(entity);
    }

    public async Task<PromptSet?> GetByNameAsync(PromptSetName name, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(name);
        var entity = await _dbContext.PromptSets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => EF.Functions.Collate(p.Name, "NOCASE") == name.Value, cancellationToken);
        return entity is null ? null : ToDomain(entity);
    }

    public async Task<int> AddAsync(PromptSet promptSet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(promptSet);
        var entity = new PromptSetEntity();
        Apply(entity, promptSet);
        entity.CreatedAt = PersistedTimestamp.Format(promptSet.CreatedAt);

        var entry = _dbContext.PromptSets.Add(entity);

        if (promptSet.UseSession)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return entity.Id;
        }

        // use_session is configured with HasDefaultValue(1) and 0 is the CLR sentinel, so EF Core omits an
        // explicit 0 from the INSERT and the store default (1) wins. Persist false as INSERT + UPDATE, atomically
        // (joining the caller's transaction when one is already open).
        var ownTransaction = _dbContext.Database.CurrentTransaction is null
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        await using (ownTransaction)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            var useSession = entry.Property(p => p.UseSession);
            useSession.CurrentValue = 0;
            useSession.IsModified = true;
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(cancellationToken);
            }
        }

        return entity.Id;
    }

    public async Task UpdateAsync(PromptSet promptSet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(promptSet);
        var entity = await _dbContext.PromptSets.FindAsync([promptSet.Id], cancellationToken)
            ?? throw new PromptSetNotFoundException(promptSet.Id);
        Apply(entity, promptSet);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.PromptSets.FindAsync([id], cancellationToken);
        if (entity is not null)
        {
            _dbContext.PromptSets.Remove(entity);
        }
    }

    private static void Apply(PromptSetEntity entity, PromptSet promptSet)
    {
        entity.Name = promptSet.Name.Value;
        entity.UseSession = promptSet.UseSession ? 1 : 0;
        entity.RecommendationPrompt = promptSet.Template.Text;
        entity.UpdatedAt = PersistedTimestamp.Format(promptSet.UpdatedAt);
    }

    private static PromptSet ToDomain(PromptSetEntity entity)
    {
        var createdAt = PersistedTimestamp.Parse(entity.CreatedAt);
        var updatedAt = PersistedTimestamp.Parse(entity.UpdatedAt);

        // Legacy rows may carry an unparsable or skewed updated_at; clamp so the aggregate invariant holds.
        return PromptSet.Create(
            entity.Id,
            PromptSetName.Create(entity.Name),
            entity.UseSession != 0,
            PromptTemplate.Create(entity.RecommendationPrompt),
            createdAt,
            updatedAt < createdAt ? createdAt : updatedAt);
    }
}
