using Reco.Domain.Common;

namespace Reco.Domain.Tests.Common;

public class ValueObjectTests
{
    [Fact]
    public void Equals_SameReference_ReturnsTrue()
    {
        var money = new Money(10m, "EUR");

        money.Equals(money).Should().BeTrue();
    }

    [Fact]
    public void Equals_EqualComponents_ReturnsTrue()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(10m, "EUR");

        left.Equals(right).Should().BeTrue();
    }

    [Fact]
    public void Equals_DifferentFirstComponent_ReturnsFalse()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(11m, "EUR");

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_DifferentSecondComponent_ReturnsFalse()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(10m, "USD");

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_NullComponentOnLeftOnly_ReturnsFalse()
    {
        var left = new Money(10m, null);
        var right = new Money(10m, "EUR");

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_NullComponentOnRightOnly_ReturnsFalse()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(10m, null);

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_NullComponentOnBothSides_ReturnsTrue()
    {
        var left = new Money(10m, null);
        var right = new Money(10m, null);

        left.Equals(right).Should().BeTrue();
    }

    [Fact]
    public void Equals_DifferentRuntimeTypesWithEqualComponents_ReturnsFalse()
    {
        ValueObject left = new Money(10m, "EUR");
        ValueObject right = new OtherMoney(10m, "EUR");

        left.Equals(right).Should().BeFalse();
    }

    [Fact]
    public void Equals_DifferentComponentCounts_ReturnsFalse()
    {
        var left = new Tags("a", "b");
        var right = new Tags("a", "b", "c");

        left.Equals(right).Should().BeFalse();
        right.Equals(left).Should().BeFalse();
    }

    [Fact]
    public void EqualsValueObject_Null_ReturnsFalse()
    {
        var money = new Money(10m, "EUR");

        money.Equals((ValueObject?)null).Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_Null_ReturnsFalse()
    {
        var money = new Money(10m, "EUR");

        money.Equals((object?)null).Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_NonValueObject_ReturnsFalse()
    {
        var money = new Money(10m, "EUR");

        money.Equals((object)"EUR").Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_EqualValueObject_ReturnsTrue()
    {
        var money = new Money(10m, "EUR");
        object other = new Money(10m, "EUR");

        money.Equals(other).Should().BeTrue();
    }

    [Fact]
    public void EqualsObject_DifferentRuntimeTypeWithEqualComponents_ReturnsFalse()
    {
        var money = new Money(10m, "EUR");
        object other = new OtherMoney(10m, "EUR");

        money.Equals(other).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_BothNull_ReturnsTrue()
    {
        Money? left = null;
        Money? right = null;

        (left == right).Should().BeTrue();
        (left != right).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_LeftNull_ReturnsFalse()
    {
        Money? left = null;
        var right = new Money(10m, "EUR");

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_RightNull_ReturnsFalse()
    {
        var left = new Money(10m, "EUR");
        Money? right = null;

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_EqualComponents_ReturnsTrue()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(10m, "EUR");

        (left == right).Should().BeTrue();
        (left != right).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_DifferentComponents_ReturnsFalse()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(20m, "EUR");

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_DifferentRuntimeTypesWithEqualComponents_ReturnsFalse()
    {
        ValueObject left = new Money(10m, "EUR");
        ValueObject right = new OtherMoney(10m, "EUR");

        (left == right).Should().BeFalse();
        (left != right).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_EqualComponents_ReturnsEqualHashCodes()
    {
        var left = new Money(10m, "EUR");
        var right = new Money(10m, "EUR");

        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithNullComponent_DoesNotThrowAndIsStable()
    {
        var money = new Money(10m, null);

        var act = () => money.GetHashCode();

        act.Should().NotThrow();
        money.GetHashCode().Should().Be(money.GetHashCode());
    }

    [Fact]
    public void GetHashCode_EqualObjectsWithNullComponents_ReturnsEqualHashCodes()
    {
        var left = new Money(10m, null);
        var right = new Money(10m, null);

        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void GetHashCode_AllComponentsNull_DoesNotThrowAndIsStable()
    {
        var left = new Tags(null, null);
        var right = new Tags(null, null);

        var act = () => left.GetHashCode();

        act.Should().NotThrow();
        left.GetHashCode().Should().Be(right.GetHashCode());
        left.Should().Be(right);
    }

    private sealed class Money : ValueObject
    {
        public Money(decimal amount, string? currency)
        {
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string? Currency { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }

    private sealed class OtherMoney : ValueObject
    {
        public OtherMoney(decimal amount, string? currency)
        {
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string? Currency { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }

    private sealed class Tags : ValueObject
    {
        private readonly string?[] _values;

        public Tags(params string?[] values)
        {
            _values = values;
        }

        protected override IEnumerable<object?> GetEqualityComponents() => _values;
    }
}
