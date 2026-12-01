using Reco.Domain.Common;

namespace Reco.Domain.Tests.Common;

public class AggregateRootTests
{
    [Fact]
    public void Constructor_WithId_AssignsIdAndStartsWithNoEvents()
    {
        var aggregate = new TestAggregate(10);

        aggregate.Id.Should().Be(10);
        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_Parameterless_CreatesTransientAggregateWithNoEvents()
    {
        var aggregate = new TestAggregate();

        aggregate.Id.Should().Be(default);
        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void AggregateRoot_IsAnEntity()
    {
        var aggregate = new TestAggregate(1);

        aggregate.Should().BeAssignableTo<Entity<int>>();
    }

    [Fact]
    public void RaiseDomainEvent_SingleEvent_IsExposedInDomainEvents()
    {
        var aggregate = new TestAggregate(1);
        var domainEvent = new TestEvent(DateTimeOffset.UnixEpoch);

        aggregate.Raise(domainEvent);

        aggregate.DomainEvents.Should().ContainSingle().Which.Should().BeSameAs(domainEvent);
    }

    [Fact]
    public void RaiseDomainEvent_MultipleEvents_PreservesRaiseOrder()
    {
        var aggregate = new TestAggregate(1);
        var first = new TestEvent(DateTimeOffset.UnixEpoch);
        var second = new TestEvent(DateTimeOffset.UnixEpoch.AddMinutes(1));
        var third = new TestEvent(DateTimeOffset.UnixEpoch.AddMinutes(2));

        aggregate.Raise(first);
        aggregate.Raise(second);
        aggregate.Raise(third);

        aggregate.DomainEvents.Should().HaveCount(3)
            .And.ContainInOrder(first, second, third);
    }

    [Fact]
    public void RaiseDomainEvent_Null_ThrowsArgumentNullException()
    {
        var aggregate = new TestAggregate(1);

        var act = () => aggregate.Raise(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("domainEvent");
        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ClearDomainEvents_RemovesAllEvents()
    {
        var aggregate = new TestAggregate(1);
        aggregate.Raise(new TestEvent(DateTimeOffset.UnixEpoch));
        aggregate.Raise(new TestEvent(DateTimeOffset.UnixEpoch));

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ClearDomainEvents_WhenEmpty_LeavesCollectionEmpty()
    {
        var aggregate = new TestAggregate(1);

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void DomainEvents_IsNotAMutableList()
    {
        var aggregate = new TestAggregate(1);
        aggregate.Raise(new TestEvent(DateTimeOffset.UnixEpoch));

        aggregate.DomainEvents.Should().NotBeAssignableTo<List<IDomainEvent>>();
    }

    [Fact]
    public void DomainEvents_CannotBeMutatedThroughCollectionInterface()
    {
        var aggregate = new TestAggregate(1);
        var existing = new TestEvent(DateTimeOffset.UnixEpoch);
        aggregate.Raise(existing);

        var asCollection = aggregate.DomainEvents as ICollection<IDomainEvent>;
        var add = () => asCollection!.Add(new TestEvent(DateTimeOffset.UnixEpoch));
        var clear = () => asCollection!.Clear();

        asCollection.Should().NotBeNull();
        asCollection!.IsReadOnly.Should().BeTrue();
        add.Should().Throw<NotSupportedException>();
        clear.Should().Throw<NotSupportedException>();
        aggregate.DomainEvents.Should().ContainSingle().Which.Should().BeSameAs(existing);
    }

    [Fact]
    public void DomainEvent_ExposesOccurredOn()
    {
        var occurredOn = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        IDomainEvent domainEvent = new TestEvent(occurredOn);

        domainEvent.OccurredOn.Should().Be(occurredOn);
    }

    private sealed record TestEvent(DateTimeOffset OccurredOn) : IDomainEvent;

    private sealed class TestAggregate : AggregateRoot<int>
    {
        public TestAggregate(int id) : base(id)
        {
        }

        public TestAggregate()
        {
        }

        public void Raise(IDomainEvent domainEvent) => RaiseDomainEvent(domainEvent);
    }
}
