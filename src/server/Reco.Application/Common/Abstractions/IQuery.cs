using MediatR;

namespace Reco.Application.Common.Abstractions;

/// <summary>A read-only request that returns <typeparamref name="TResponse"/>.</summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;
