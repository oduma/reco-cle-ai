// -----------------------------------------------------------------------------
// API contract under test (Sub-Issue #31, Epic #6):
//   namespace Reco.Application
//     public static class DependencyInjection
//       public static IServiceCollection AddApplication(this IServiceCollection services)
//   namespace Reco.Application.Common.Abstractions
//     ICommand : IRequest; ICommand<out TResponse> : IRequest<TResponse>
//     IQuery<out TResponse> : IRequest<TResponse>
//     IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken cancellationToken = default); }
//     IDateTimeProvider { DateTimeOffset UtcNow { get; } DateOnly UtcToday { get; } }
//     IDomainEventDispatcher { Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents,
//                                                 CancellationToken cancellationToken = default); }
//   namespace Reco.Application.Common.Events
//     sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
//       where TDomainEvent : IDomainEvent
//     sealed class MediatRDomainEventDispatcher(IPublisher publisher) : IDomainEventDispatcher
// Test-only request types and handlers live in this (test) assembly and are registered with
//   services.AddMediatR(c => c.RegisterServicesFromAssembly(typeof(CqrsRoundTripTests).Assembly));
// -----------------------------------------------------------------------------
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;

namespace Reco.Application.Tests.Common;

public sealed record PingCommand(string Message) : ICommand<string>;

public sealed class PingCommandHandler : IRequestHandler<PingCommand, string>
{
    public Task<string> Handle(PingCommand request, CancellationToken cancellationToken) =>
        Task.FromResult($"Pong: {request.Message}");
}

public sealed record VoidCommand(string Payload) : ICommand;

public sealed class VoidCommandRecorder
{
    private readonly List<string> _payloads = [];

    public IReadOnlyList<string> Payloads => _payloads;

    public void Record(string payload) => _payloads.Add(payload);
}

public sealed class VoidCommandHandler(VoidCommandRecorder recorder) : IRequestHandler<VoidCommand>
{
    public Task Handle(VoidCommand request, CancellationToken cancellationToken)
    {
        recorder.Record(request.Payload);
        return Task.CompletedTask;
    }
}

public sealed record PingQuery(int Value) : IQuery<int>;

public sealed class PingQueryHandler : IRequestHandler<PingQuery, int>
{
    public Task<int> Handle(PingQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(request.Value * 2);
}

public class CqrsRoundTripTests
{
    [Fact]
    public async Task Send_CommandWithResponse_RoundTripsThroughSender()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await sender.Send(new PingCommand("hello"));

        result.Should().Be("Pong: hello");
    }

    [Fact]
    public async Task Send_VoidCommand_InvokesItsHandler()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await sender.Send(new VoidCommand("payload"));

        provider.GetRequiredService<VoidCommandRecorder>().Payloads.Should().Equal("payload");
    }

    [Fact]
    public async Task Send_Query_RoundTripsThroughSender()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await sender.Send(new PingQuery(21));

        result.Should().Be(42);
    }

    [Fact]
    public void ICommandOfT_IsAMediatRRequestWithResponse()
    {
        typeof(IRequest<string>).IsAssignableFrom(typeof(ICommand<string>)).Should().BeTrue();
    }

    [Fact]
    public void ICommand_IsAVoidMediatRRequest()
    {
        typeof(IRequest).IsAssignableFrom(typeof(ICommand)).Should().BeTrue();
    }

    [Fact]
    public void IQueryOfT_IsAMediatRRequestWithResponse()
    {
        typeof(IRequest<int>).IsAssignableFrom(typeof(IQuery<int>)).Should().BeTrue();
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddMediatR(c => c.RegisterServicesFromAssembly(typeof(CqrsRoundTripTests).Assembly));
        services.AddSingleton<VoidCommandRecorder>();
        return services.BuildServiceProvider();
    }
}
