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
//       - null publisher -> ArgumentNullException
//       - DispatchAsync: null collection or null element -> ArgumentNullException;
//         wraps each event in DomainEventNotification<runtime type>; publishes sequentially
//         in order; passes the CancellationToken through.
// The assertions inspect IPublisher.ReceivedCalls() so they hold whichever Publish overload
// (Publish(object, ct) or Publish<TNotification>(TNotification, ct)) the implementation uses.
// -----------------------------------------------------------------------------
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Application.Common.Events;
using Reco.Domain.Common;

namespace Reco.Application.Tests.Common;

public sealed record TestEvent(string Name, DateTimeOffset OccurredOn) : IDomainEvent;

public sealed record OtherTestEvent(int Number, DateTimeOffset OccurredOn) : IDomainEvent;

public sealed class TestEventRecorder
{
    private readonly List<TestEvent> _events = [];

    public IReadOnlyList<TestEvent> Events => _events;

    public void Record(TestEvent domainEvent) => _events.Add(domainEvent);
}

public sealed class TestEventNotificationHandler(TestEventRecorder recorder)
    : INotificationHandler<DomainEventNotification<TestEvent>>
{
    public Task Handle(DomainEventNotification<TestEvent> notification, CancellationToken cancellationToken)
    {
        recorder.Record(notification.DomainEvent);
        return Task.CompletedTask;
    }
}

public class MediatRDomainEventDispatcherTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly IPublisher _publisher = Substitute.For<IPublisher>();

    private MediatRDomainEventDispatcher CreateSut() => new(_publisher);

    private (object Notification, CancellationToken Token)[] PublishCalls() =>
        _publisher.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IPublisher.Publish))
            .Select(c => (c.GetArguments()[0]!, (CancellationToken)c.GetArguments()[1]!))
            .ToArray();

    [Fact]
    public void Constructor_WhenPublisherIsNull_ThrowsArgumentNullException()
    {
        Action act = () => _ = new MediatRDomainEventDispatcher(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("publisher");
    }

    [Fact]
    public void Dispatcher_ImplementsIDomainEventDispatcher()
    {
        CreateSut().Should().BeAssignableTo<IDomainEventDispatcher>();
    }

    [Fact]
    public async Task DispatchAsync_WithEmptyCollection_DoesNotPublish()
    {
        await CreateSut().DispatchAsync([]);

        PublishCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task DispatchAsync_WithTwoEvents_PublishesWrappedNotificationsInOrder()
    {
        var first = new TestEvent("first", Now);
        var second = new OtherTestEvent(7, Now);

        await CreateSut().DispatchAsync([first, second]);

        var calls = PublishCalls();
        calls.Should().HaveCount(2);
        calls[0].Notification.Should().BeOfType<DomainEventNotification<TestEvent>>()
            .Which.DomainEvent.Should().BeSameAs(first);
        calls[1].Notification.Should().BeOfType<DomainEventNotification<OtherTestEvent>>()
            .Which.DomainEvent.Should().BeSameAs(second);
    }

    [Fact]
    public async Task DispatchAsync_WhenCollectionIsNull_ThrowsArgumentNullException()
    {
        Func<Task> act = () => CreateSut().DispatchAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("domainEvents");
        PublishCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task DispatchAsync_WhenCollectionContainsNullElement_ThrowsArgumentNullException()
    {
        IDomainEvent[] events = [new TestEvent("first", Now), null!];

        Func<Task> act = () => CreateSut().DispatchAsync(events);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DispatchAsync_PassesTheCancellationTokenThrough()
    {
        using var cts = new CancellationTokenSource();

        await CreateSut().DispatchAsync([new TestEvent("first", Now), new OtherTestEvent(1, Now)], cts.Token);

        PublishCalls().Select(c => c.Token).Should().Equal(cts.Token, cts.Token);
    }

    [Fact]
    public async Task DispatchAsync_WithoutToken_UsesDefaultCancellationToken()
    {
        await CreateSut().DispatchAsync([new TestEvent("first", Now)]);

        PublishCalls().Should().ContainSingle().Which.Token.Should().Be(CancellationToken.None);
    }

    [Fact]
    public async Task DispatchAsync_WithRealMediatR_DeliversEventToNotificationHandler()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddMediatR(c => c.RegisterServicesFromAssembly(typeof(MediatRDomainEventDispatcherTests).Assembly));
        services.AddSingleton<TestEventRecorder>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>();
        var domainEvent = new TestEvent("integration", Now);

        await dispatcher.DispatchAsync([domainEvent]);

        provider.GetRequiredService<TestEventRecorder>().Events.Should().ContainSingle()
            .Which.Should().BeSameAs(domainEvent);
    }
}
