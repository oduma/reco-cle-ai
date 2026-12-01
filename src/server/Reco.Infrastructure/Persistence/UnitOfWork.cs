using Reco.Application.Common.Abstractions;

namespace Reco.Infrastructure.Persistence;

/// <summary>EF Core-backed <see cref="IUnitOfWork"/> that commits the scoped <see cref="AppDbContext"/>.</summary>
internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;

    public UnitOfWork(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
