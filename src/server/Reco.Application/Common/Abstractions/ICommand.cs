using MediatR;

namespace Reco.Application.Common.Abstractions;

/// <summary>A state-changing request with no response payload.</summary>
public interface ICommand : IRequest;

/// <summary>A state-changing request that returns <typeparamref name="TResponse"/>.</summary>
public interface ICommand<out TResponse> : IRequest<TResponse>;
