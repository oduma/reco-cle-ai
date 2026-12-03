namespace ConCal.Abstractions;

/// <summary>Successful outcome of one <see cref="IConCalLlmGateway"/> batch call.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
/// <typeparam name="TItem">The result item type.</typeparam>
/// <param name="Items">At most one item per input <c>Id</c>, in no guaranteed order (CN-2).</param>
/// <param name="RetryCount">Retries actually performed; 0 means first-attempt success (CN-3).</param>
public sealed record LlmBatchResult<TItem>(IReadOnlyList<TItem> Items, int RetryCount);
