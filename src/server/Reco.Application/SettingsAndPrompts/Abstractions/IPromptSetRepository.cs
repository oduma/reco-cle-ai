using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.Abstractions;

/// <summary>
/// Persistence port for the <see cref="PromptSet"/> aggregate (<c>prompt_sets</c> table).
/// Implemented by Phase 3A (#2); read by Phase 3B (#3) to resolve the active recommendation template.
/// </summary>
/// <remarks>
/// The active prompt set name is a setting (<c>ACTIVE_PROMPT_SET_NAME</c>) and is therefore read and
/// written through <see cref="IAppSettingsRepository"/>, not here.
/// </remarks>
public interface IPromptSetRepository
{
    /// <summary>Returns every prompt set ordered by name. Phase 3A (#2).</summary>
    Task<IReadOnlyList<PromptSet>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the prompt set with <paramref name="id"/>, or <see langword="null"/>. Phase 3A (#2).</summary>
    Task<PromptSet?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the prompt set whose name equals <paramref name="name"/> (case-insensitive, as
    /// <see cref="PromptSetName"/> equality), or <see langword="null"/>. Phase 3A (#2).
    /// </summary>
    Task<PromptSet?> GetByNameAsync(PromptSetName name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts a transient prompt set (created with id <c>0</c>) and returns the store-generated id.
    /// The implementation flushes to obtain the id. Phase 3A (#2).
    /// </summary>
    Task<int> AddAsync(PromptSet promptSet, CancellationToken cancellationToken = default);

    /// <summary>Persists the name, session flag, template and timestamp of an existing prompt set. Phase 3A (#2).</summary>
    Task UpdateAsync(PromptSet promptSet, CancellationToken cancellationToken = default);

    /// <summary>Deletes the prompt set with <paramref name="id"/>; a missing id is a no-op. Phase 3A (#2).</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
