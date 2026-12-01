using Reco.Domain.Common;
using Reco.Domain.SessionHistory;

namespace Reco.Domain.Tests.SessionHistory;

// Contract (Reco.Domain.SessionHistory):
//   public sealed class MemoryWindow : ValueObject
//   {
//       // used < 0 or capacity < 0 -> DomainException.
//       public static MemoryWindow Create(int used, int capacity);
//       public int    Used             { get; } // active AI replies
//       public int    Capacity         { get; } // SESSION_MEMORY_SIZE
//       public double FillRatio        { get; } // Capacity > 0 ? (double)Used / Capacity : 0.0
//       public bool   RequiresEviction { get; } // Used > Capacity
//       public int    ExcessCount      { get; } // Math.Max(0, Used - Capacity)
//   }
//   Equality components: Used, Capacity.
public class MemoryWindowTests
{
    [Theory]
    [InlineData(-1, 25)]
    [InlineData(0, -1)]
    [InlineData(-5, -5)]
    public void Create_Negative_ThrowsDomainException(int used, int capacity)
    {
        Action act = () => MemoryWindow.Create(used, capacity);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_RoundTripsProperties()
    {
        var window = MemoryWindow.Create(5, 25);

        window.Used.Should().Be(5);
        window.Capacity.Should().Be(25);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void FillRatio_ZeroCapacity_IsZero(int used)
    {
        MemoryWindow.Create(used, 0).FillRatio.Should().Be(0.0);
    }

    [Theory]
    [InlineData(5, 25, 0.2)]
    [InlineData(25, 25, 1.0)]
    [InlineData(30, 25, 1.2)]
    [InlineData(0, 25, 0.0)]
    public void FillRatio_PositiveCapacity_IsUsedOverCapacity(int used, int capacity, double expected)
    {
        MemoryWindow.Create(used, capacity).FillRatio.Should().BeApproximately(expected, 1e-12);
    }

    [Theory]
    [InlineData(24, 25, false, 0)]
    [InlineData(25, 25, false, 0)]
    [InlineData(26, 25, true, 1)]
    [InlineData(30, 25, true, 5)]
    [InlineData(2, 0, true, 2)]
    public void RequiresEvictionAndExcessCount_FollowUsedVersusCapacity(
        int used, int capacity, bool requiresEviction, int excess)
    {
        var window = MemoryWindow.Create(used, capacity);

        window.RequiresEviction.Should().Be(requiresEviction);
        window.ExcessCount.Should().Be(excess);
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        (MemoryWindow.Create(3, 25) == MemoryWindow.Create(3, 25)).Should().BeTrue();
        (MemoryWindow.Create(3, 25) != MemoryWindow.Create(4, 25)).Should().BeTrue();
    }
}
