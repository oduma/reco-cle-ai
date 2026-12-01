using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class SimilarityScore : ValueObject
//   {
//       public static SimilarityScore Zero { get; }   // Value 0.0
//       public static SimilarityScore Full { get; }   // Value 1.0
//       public static SimilarityScore From(double value); // < 0, > 1, NaN, +/-Infinity -> DomainException
//       public double Value { get; }
//       public bool MeetsThreshold(SimilarityScore threshold); // Value >= threshold.Value; null -> ArgumentNullException
//   }
//   Equality component: Value.
public class SimilarityScoreTests
{
    [Theory]
    [InlineData(-0.0001)]
    [InlineData(-1.0)]
    [InlineData(1.0001)]
    [InlineData(2.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void From_OutOfRange_ThrowsDomainException(double value)
    {
        Action act = () => SimilarityScore.From(value);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(0.75)]
    [InlineData(1.0)]
    public void From_InRange_ExposesValue(double value)
    {
        var score = SimilarityScore.From(value);

        score.Value.Should().Be(value);
    }

    [Fact]
    public void Zero_HasValueZero()
    {
        SimilarityScore.Zero.Value.Should().Be(0.0);
    }

    [Fact]
    public void Full_HasValueOne()
    {
        SimilarityScore.Full.Value.Should().Be(1.0);
    }

    [Fact]
    public void MeetsThreshold_Below_ReturnsFalse()
    {
        SimilarityScore.From(0.74).MeetsThreshold(SimilarityScore.From(0.75)).Should().BeFalse();
    }

    [Fact]
    public void MeetsThreshold_Equal_ReturnsTrue()
    {
        SimilarityScore.From(0.75).MeetsThreshold(SimilarityScore.From(0.75)).Should().BeTrue();
    }

    [Fact]
    public void MeetsThreshold_Above_ReturnsTrue()
    {
        SimilarityScore.From(0.9).MeetsThreshold(SimilarityScore.From(0.75)).Should().BeTrue();
    }

    [Fact]
    public void MeetsThreshold_NullThreshold_ThrowsArgumentNullException()
    {
        Action act = () => SimilarityScore.Full.MeetsThreshold(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Equality_SameValue_AreEqual()
    {
        SimilarityScore.From(1.0).Should().Be(SimilarityScore.Full);
        SimilarityScore.From(0.0).Should().Be(SimilarityScore.Zero);
        (SimilarityScore.From(0.5) == SimilarityScore.From(0.5)).Should().BeTrue();
    }

    [Fact]
    public void Equality_DifferentValue_AreNotEqual()
    {
        SimilarityScore.From(0.5).Should().NotBe(SimilarityScore.From(0.6));
    }
}
