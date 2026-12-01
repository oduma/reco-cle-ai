namespace Reco.Application.Common.Abstractions;

/// <summary>Commits the changes tracked during a single application operation.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
