// -----------------------------------------------------------------------------
// API contract under test (Sub-Issue #31, Epic #6):
//   namespace Reco.Application
//     public static class DependencyInjection
//       public static IServiceCollection AddApplication(this IServiceCollection services)
//         - null services -> ArgumentNullException
//         - registers MediatR from the Reco.Application assembly
//         - registers IDomainEventDispatcher -> MediatRDomainEventDispatcher (scoped)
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
// -----------------------------------------------------------------------------
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Application.Common.Events;

namespace Reco.Application.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_ReturnsTheSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddApplication();

        result.Should().BeSameAs(services);
    }

    [Fact]
    public void AddApplication_WhenServicesIsNull_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        Action act = () => services.AddApplication();

        act.Should().Throw<ArgumentNullException>().WithParameterName("services");
    }

    [Fact]
    public void AddApplication_RegistersMediatRSender()
    {
        using var scope = BuildProvider().CreateScope();

        scope.ServiceProvider.GetService<ISender>().Should().NotBeNull();
    }

    [Fact]
    public void AddApplication_RegistersMediatRPublisher()
    {
        using var scope = BuildProvider().CreateScope();

        scope.ServiceProvider.GetService<IPublisher>().Should().NotBeNull();
    }

    [Fact]
    public void AddApplication_RegistersMediator()
    {
        using var scope = BuildProvider().CreateScope();

        scope.ServiceProvider.GetService<IMediator>().Should().NotBeNull();
    }

    [Fact]
    public void AddApplication_RegistersMediatRDomainEventDispatcher()
    {
        using var scope = BuildProvider().CreateScope();

        scope.ServiceProvider.GetService<IDomainEventDispatcher>()
            .Should().BeOfType<MediatRDomainEventDispatcher>();
    }

    [Fact]
    public void AddApplication_RegistersDomainEventDispatcherAsScoped()
    {
        var services = new ServiceCollection();

        services.AddApplication();

        services.Should().ContainSingle(d => d.ServiceType == typeof(IDomainEventDispatcher))
            .Which.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
}
