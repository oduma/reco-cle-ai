using System.Runtime.CompilerServices;
using Reco.Domain.Common;

namespace Reco.Domain.Tests.Common;

public class EntityTests
{
    [Fact]
    public void Constructor_WithId_AssignsId()
    {
        var entity = new TestEntity(42);

        entity.Id.Should().Be(42);
    }

    [Fact]
    public void Constructor_Parameterless_CreatesTransientEntityWithDefaultId()
    {
        var entity = new TestEntity();

        entity.Id.Should().Be(default);
    }

    [Fact]
    public void Equals_SameReference_ReturnsTrue()
    {
        var entity = new TestEntity(1);

        entity.Equals(entity).Should().BeTrue();
    }

    [Fact]
    public void Equals_SameReference_WhenTransient_ReturnsTrue()
    {
        var entity = new TestEntity();

        entity.Equals(entity).Should().BeTrue();
    }

    [Fact]
    public void Equals_Null_ReturnsFalse()
    {
        var entity = new TestEntity(1);

        entity.Equals(null).Should().BeFalse();
    }

    [Fact]
    public void Equals_NonEntityObject_ReturnsFalse()
    {
        var entity = new TestEntity(1);

        entity.Equals("not an entity").Should().BeFalse();
    }

    [Fact]
    public void Equals_OtherRuntimeTypeWithSameId_ReturnsFalse()
    {
        var entity = new TestEntity(1);
        var other = new OtherEntity(1);

        entity.Equals(other).Should().BeFalse();
    }

    [Fact]
    public void Equals_BothTransientWithDifferentReferences_ReturnsFalse()
    {
        var left = new TestEntity();
        var right = new TestEntity();

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_ThisTransientOtherPersisted_ReturnsFalse()
    {
        var transient = new TestEntity();
        var persisted = new TestEntity(1);

        transient.Equals(persisted).Should().BeFalse();
    }

    [Fact]
    public void Equals_ThisPersistedOtherTransient_ReturnsFalse()
    {
        var persisted = new TestEntity(1);
        var transient = new TestEntity();

        persisted.Equals(transient).Should().BeFalse();
    }

    [Fact]
    public void Equals_BothTransientGuidEntities_ReturnsFalse()
    {
        var left = new TestGuidEntity(Guid.Empty);
        var right = new TestGuidEntity(Guid.Empty);

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_EqualGuidIds_ReturnsTrue()
    {
        var id = Guid.NewGuid();

        new TestGuidEntity(id).Equals(new TestGuidEntity(id)).Should().BeTrue();
    }

    [Fact]
    public void Equals_EqualIdsDifferentReferences_ReturnsTrue()
    {
        var left = new TestEntity(7);
        var right = new TestEntity(7);

        left.Equals(right).Should().BeTrue();
    }

    [Fact]
    public void Equals_DifferentIds_ReturnsFalse()
    {
        var left = new TestEntity(7);
        var right = new TestEntity(8);

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_BothNull_ReturnsTrue()
    {
        TestEntity? left = null;
        TestEntity? right = null;

        (left == right).Should().BeTrue();
        (left != right).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_LeftNull_ReturnsFalse()
    {
        TestEntity? left = null;
        var right = new TestEntity(1);

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_RightNull_ReturnsFalse()
    {
        var left = new TestEntity(1);
        TestEntity? right = null;

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_EqualIds_ReturnsTrue()
    {
        var left = new TestEntity(3);
        var right = new TestEntity(3);

        (left == right).Should().BeTrue();
        (left != right).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_DifferentIds_ReturnsFalse()
    {
        var left = new TestEntity(3);
        var right = new TestEntity(4);

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_DifferentRuntimeTypesWithSameId_ReturnsFalse()
    {
        Entity<int> left = new TestEntity(5);
        Entity<int> right = new OtherEntity(5);

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_EqualIds_ReturnsEqualHashCodes()
    {
        var left = new TestEntity(9);
        var right = new TestEntity(9);

        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void GetHashCode_PersistedEntity_CombinesRuntimeTypeAndId()
    {
        var entity = new TestEntity(9);

        entity.GetHashCode().Should().Be(HashCode.Combine(typeof(TestEntity), 9));
    }

    [Fact]
    public void GetHashCode_TransientEntity_FallsBackToReferenceHashCode()
    {
        var entity = new TestEntity();

        entity.GetHashCode().Should().Be(RuntimeHelpers.GetHashCode(entity));
    }

    [Fact]
    public void GetHashCode_TransientEntity_IsStableAcrossCalls()
    {
        var entity = new TestEntity();

        entity.GetHashCode().Should().Be(entity.GetHashCode());
    }

    private sealed class TestEntity : Entity<int>
    {
        public TestEntity(int id) : base(id)
        {
        }

        public TestEntity()
        {
        }
    }

    private sealed class OtherEntity : Entity<int>
    {
        public OtherEntity(int id) : base(id)
        {
        }
    }

    private sealed class TestGuidEntity : Entity<Guid>
    {
        public TestGuidEntity(Guid id) : base(id)
        {
        }
    }
}
