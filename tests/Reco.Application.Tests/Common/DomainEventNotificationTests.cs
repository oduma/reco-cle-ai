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
// -----------------------------------------------------------------------------
using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.Common.Events;

namespace Reco.Application.Tests.Common;

public class DomainEventNotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_HoldsTheDomainEvent()
    {
        var domainEvent = new TestEvent("held", Now);

        var notification = new DomainEventNotification<TestEvent>(domainEvent);

        notification.DomainEvent.Should().BeSameAs(domainEvent);
    }

    [Fact]
    public void Notifications_WrappingEqualEvents_AreEqual()
    {
        var left = new DomainEventNotification<TestEvent>(new TestEvent("same", Now));
        var right = new DomainEventNotification<TestEvent>(new TestEvent("same", Now));

        left.Should().Be(right);
        (left == right).Should().BeTrue();
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Notifications_WrappingDifferentEvents_AreNotEqual()
    {
        var left = new DomainEventNotification<TestEvent>(new TestEvent("one", Now));
        var right = new DomainEventNotification<TestEvent>(new TestEvent("two", Now));

        left.Should().NotBe(right);
    }

    [Fact]
    public void Notification_ImplementsINotification()
    {
        new DomainEventNotification<TestEvent>(new TestEvent("n", Now))
            .Should().BeAssignableTo<INotification>();
    }

    [Fact]
    public void NotificationType_IsSealed()
    {
        typeof(DomainEventNotification<TestEvent>).IsSealed.Should().BeTrue();
    }
}

public class ApplicationAbstractionsTests
{
    [Fact]
    public async Task IUnitOfWork_IsAnInterfaceThatCanBeSubstituted()
    {
        typeof(IUnitOfWork).IsInterface.Should().BeTrue();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(3);

        var saved = await unitOfWork.SaveChangesAsync();

        saved.Should().Be(3);
    }

    [Fact]
    public void IDateTimeProvider_IsAnInterfaceThatCanBeSubstituted()
    {
        typeof(IDateTimeProvider).IsInterface.Should().BeTrue();
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(now);
        clock.UtcToday.Returns(DateOnly.FromDateTime(now.UtcDateTime));

        clock.UtcNow.Should().Be(now);
        clock.UtcToday.Should().Be(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void IDomainEventDispatcher_IsAnInterface()
    {
        typeof(IDomainEventDispatcher).IsInterface.Should().BeTrue();
    }
}
