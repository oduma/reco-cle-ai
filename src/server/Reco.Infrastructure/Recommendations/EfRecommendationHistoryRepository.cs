using Microsoft.EntityFrameworkCore;
using Reco.Application.Recommendations.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Infrastructure.Common;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Recommendations;

/// <summary>
/// EF Core implementation of <see cref="IRecommendationHistoryRepository"/> over <c>recommendation_history</c>
/// (Epic #3 FR-3.3). The stored format is that of the legacy ADO.NET repository: trimmed artist/title/album TEXT
/// and <c>recorded_at</c> as a round-trip ("O") UTC string.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="AppendAsync"/> and <see cref="TrimAsync"/> only stage changes; one
/// <see cref="Application.Common.Abstractions.IUnitOfWork"/> commit applies both atomically. The repository is
/// scoped like its <see cref="AppDbContext"/> and remembers the rows it staged, in order, so a trim can count them
/// as the newest rows (SQLite <c>AUTOINCREMENT</c> gives them ids above every persisted row).
/// </para>
/// <para>
/// Reads use committed data only and skip malformed legacy rows (blank artist or title); an unparsable
/// <c>recorded_at</c> maps to the Unix epoch so the track still counts for the no-repeat rule.
/// </para>
/// </remarks>
internal sealed class EfRecommendationHistoryRepository : IRecommendationHistoryRepository
{
    private readonly AppDbContext _dbContext;

    /// <summary>Rows staged by <see cref="AppendAsync"/> in this context, oldest first.</summary>
    private readonly List<RecommendationHistoryEntity> _staged = [];

    public EfRecommendationHistoryRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task AppendAsync(IEnumerable<RecommendationHistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var list = entries.ToList();
        foreach (var entry in list)
        {
            ArgumentNullException.ThrowIfNull(entry, nameof(entries));
        }

        foreach (var entry in list)
        {
            var entity = new RecommendationHistoryEntity
            {
                Artist = entry.Track.Artist,
                Title = entry.Track.Title,
                Album = entry.Track.Album,
                RecordedAt = PersistedTimestamp.Format(entry.RecordedAt),
            };
            _dbContext.RecommendationHistory.Add(entity);
            _staged.Add(entity);
        }

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<RecommendationHistoryEntry>> GetRecentAsync(int limit, CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
        {
            return [];
        }

        // The blank filter runs in SQL so the limit is filled with usable rows; ToDomain still guards against
        // values SQLite's trim() keeps (tabs, newlines).
        var rows = await _dbContext.RecommendationHistory
            .AsNoTracking()
            .Where(e => !string.IsNullOrWhiteSpace(e.Artist) && !string.IsNullOrWhiteSpace(e.Title))
            .OrderByDescending(e => e.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return rows.Select(ToDomain).OfType<RecommendationHistoryEntry>().ToList();
    }

    public async Task TrimAsync(int maxRows, CancellationToken cancellationToken = default)
    {
        var keep = Math.Max(0, maxRows);

        // Forget rows that were committed (now persisted) or detached by someone else since they were staged.
        _staged.RemoveAll(e => _dbContext.Entry(e).State != EntityState.Added);

        var surplusStaged = _staged.Count - keep;
        if (surplusStaged > 0)
        {
            foreach (var entity in _staged.Take(surplusStaged))
            {
                _dbContext.Entry(entity).State = EntityState.Detached;
            }

            _staged.RemoveRange(0, surplusStaged);
        }

        // The staged rows are the newest; the rest of the cap goes to the newest persisted rows.
        var oldest = await _dbContext.RecommendationHistory
            .OrderByDescending(e => e.Id)
            .Skip(keep - _staged.Count)
            .ToListAsync(cancellationToken);
        _dbContext.RecommendationHistory.RemoveRange(oldest);
    }

    /// <summary>Rehydrates a stored row, or returns <see langword="null"/> for a malformed legacy row.</summary>
    private static RecommendationHistoryEntry? ToDomain(RecommendationHistoryEntity row)
    {
        try
        {
            return RecommendationHistoryEntry.Create(
                row.Id,
                TrackIdentity.Create(row.Title, row.Artist, row.Album),
                PersistedTimestamp.Parse(row.RecordedAt));
        }
        catch (DomainException)
        {
            return null;
        }
    }
}
