using ConCal.Configuration;
using ConCal.Llm.Resilience;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Resilience;

/// <summary>Issue #120 / Epic #96 FR-7.3, AC-10: capped exponential backoff and full jitter.</summary>
public class BackoffCalculatorTests
{
    private static LlmRetryOptions Options(bool useJitter = false, int initial = 1000, int max = 60000) =>
        new() { InitialBackoffMs = initial, MaxBackoffMs = max, UseJitter = useJitter };

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    [InlineData(5, 16)]
    [InlineData(6, 32)]
    [InlineData(7, 60)]
    [InlineData(1000, 60)]
    [InlineData(int.MaxValue, 60)]
    public void BaseDelay_IsCappedExponential_WithoutOverflow(int retry, int expectedSeconds)
    {
        BackoffCalculator.BaseDelay(retry, Options()).Should().Be(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void BaseDelay_InitialAboveMax_IsCappedFromFirstRetry()
    {
        BackoffCalculator.BaseDelay(1, Options(initial: 5000, max: 3000)).Should().Be(TimeSpan.FromSeconds(3));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(1000)]
    public void Delay_WithoutJitter_IsExactBase_AndDoesNotConsultJitter(int retry)
    {
        var jitter = new FixedJitterSource(0.25);

        BackoffCalculator.Delay(retry, Options(), jitter).Should().Be(BackoffCalculator.BaseDelay(retry, Options()));
        jitter.Calls.Should().Be(0);
    }

    [Theory]
    [InlineData(0.0, 1)]
    [InlineData(0.5, 1)]
    [InlineData(0.999, 1)]
    [InlineData(0.0, 3)]
    [InlineData(0.5, 3)]
    [InlineData(0.999, 3)]
    [InlineData(0.5, 7)]
    [InlineData(0.999, 1000)]
    public void Delay_WithJitter_IsFullJitterOfBase_WithinZeroAndBase(double sample, int retry)
    {
        var options = Options(useJitter: true);
        var jitter = new FixedJitterSource(sample);
        var baseDelay = BackoffCalculator.BaseDelay(retry, options);

        var delay = BackoffCalculator.Delay(retry, options, jitter);

        delay.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero).And.BeLessThanOrEqualTo(baseDelay);
        delay.Should().BeLessThanOrEqualTo(TimeSpan.FromMilliseconds(options.MaxBackoffMs));
        delay.Should().BeCloseTo(TimeSpan.FromMilliseconds(sample * baseDelay.TotalMilliseconds), TimeSpan.FromMilliseconds(1));
        jitter.Calls.Should().Be(1);
    }
}

/// <summary>Issue #120: the production jitter source.</summary>
public class RandomJitterSourceTests
{
    [Fact]
    public void NextDouble_ThousandSamples_AllInHalfOpenUnitInterval()
    {
        IJitterSource source = new RandomJitterSource();

        var samples = Enumerable.Range(0, 1000).Select(_ => source.NextDouble()).ToList();

        samples.Should().OnlyContain(v => v >= 0.0 && v < 1.0);
        samples.Distinct().Should().HaveCountGreaterThan(1);
    }
}
