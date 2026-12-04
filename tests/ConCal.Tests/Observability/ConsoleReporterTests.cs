using ConCal.Observability;

namespace ConCal.Tests.Observability;

public sealed class ConsoleReporterTests
{
    private static readonly string Nl = Environment.NewLine;

    // ConCalLogLevel is internal, so theory rows carry levels as ints (parameters must be public types).
    public static TheoryData<int, int> LevelMatrix()
    {
        var data = new TheoryData<int, int>();
        foreach (var minimum in Enum.GetValues<ConCalLogLevel>())
        {
            foreach (var level in Enum.GetValues<ConCalLogLevel>())
            {
                data.Add((int)minimum, (int)level);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LevelMatrix))]
    public void Write_RoutesByLevelAndFiltersByMinimum(int minimumValue, int levelValue)
    {
        var minimum = (ConCalLogLevel)minimumValue;
        var level = (ConCalLogLevel)levelValue;
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var reporter = new ConsoleReporter(stdout, stderr, minimum);

        reporter.Write(level, "hello");

        var expectedEnabled = minimum != ConCalLogLevel.None && level != ConCalLogLevel.None && level >= minimum;
        reporter.IsEnabled(level).Should().Be(expectedEnabled);

        var expectedLine = $"{ExpectedTag(level)} hello{Nl}";
        var toStderr = level is ConCalLogLevel.Error or ConCalLogLevel.Critical;
        stdout.ToString().Should().Be(expectedEnabled && !toStderr ? expectedLine : string.Empty);
        stderr.ToString().Should().Be(expectedEnabled && toStderr ? expectedLine : string.Empty);
    }

    [Theory]
    [InlineData(nameof(ConCalLogLevel.Trace), "[TRC] m")]
    [InlineData(nameof(ConCalLogLevel.Debug), "[DBG] m")]
    [InlineData(nameof(ConCalLogLevel.Information), "[INF] m")]
    [InlineData(nameof(ConCalLogLevel.Warning), "[WRN] m")]
    [InlineData(nameof(ConCalLogLevel.Error), "[ERR] m")]
    [InlineData(nameof(ConCalLogLevel.Critical), "[CRT] m")]
    public void Write_PrefixesFixedLevelTagWithoutTimestamp(string levelName, string expected)
    {
        var level = Enum.Parse<ConCalLogLevel>(levelName);
        var writer = new StringWriter();
        var reporter = new ConsoleReporter(writer, writer, ConCalLogLevel.Trace);

        reporter.Write(level, "m");

        writer.ToString().Should().Be(expected + Nl);
    }

    [Fact]
    public void Write_DoesNotReSanitizeTrustedMessage()
    {
        var writer = new StringWriter();
        var reporter = new ConsoleReporter(writer, writer, ConCalLogLevel.Trace);

        reporter.Write(ConCalLogLevel.Information, "a\tb");

        writer.ToString().Should().Be("[INF] a\tb" + Nl);
    }

    [Fact]
    public void Write_FlushesAfterEachLine()
    {
        var stdout = Substitute.For<TextWriter>();
        var stderr = Substitute.For<TextWriter>();
        var reporter = new ConsoleReporter(stdout, stderr, ConCalLogLevel.Trace);

        reporter.Write(ConCalLogLevel.Information, "out");
        reporter.Write(ConCalLogLevel.Critical, "err");

        Received.InOrder(() =>
        {
            stdout.WriteLine("[INF] out");
            stdout.Flush();
        });
        Received.InOrder(() =>
        {
            stderr.WriteLine("[CRT] err");
            stderr.Flush();
        });
    }

    [Fact]
    public void Write_Disabled_DoesNotTouchWriters()
    {
        var stdout = Substitute.For<TextWriter>();
        var stderr = Substitute.For<TextWriter>();
        var reporter = new ConsoleReporter(stdout, stderr, ConCalLogLevel.Warning);

        reporter.Write(ConCalLogLevel.Information, "quiet");

        stdout.ReceivedCalls().Should().BeEmpty();
        stderr.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public void Write_UndefinedLevel_Throws()
    {
        var writer = new StringWriter();
        var reporter = new ConsoleReporter(writer, writer, ConCalLogLevel.Trace);

        var act = () => reporter.Write((ConCalLogLevel)42, "x");

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("level");
        writer.ToString().Should().BeEmpty();
    }

    [Fact]
    public void Write_NullMessage_Throws()
    {
        var reporter = new ConsoleReporter(new StringWriter(), new StringWriter(), ConCalLogLevel.Trace);

        var act = () => reporter.Write(ConCalLogLevel.Information, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("message");
    }

    [Fact]
    public void Ctor_NullStdout_Throws()
    {
        var act = () => new ConsoleReporter(null!, new StringWriter(), ConCalLogLevel.Information);

        act.Should().Throw<ArgumentNullException>().WithParameterName("stdout");
    }

    [Fact]
    public void Ctor_NullStderr_Throws()
    {
        var act = () => new ConsoleReporter(new StringWriter(), null!, ConCalLogLevel.Information);

        act.Should().Throw<ArgumentNullException>().WithParameterName("stderr");
    }

    [Fact]
    public async Task Write_Concurrent_NeverInterleavesPartialLines()
    {
        const int Tasks = 8;
        const int WritesPerTask = 200;
        var payload = new string('x', 256);
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var reporter = new ConsoleReporter(stdout, stderr, ConCalLogLevel.Trace);

        var workers = Enumerable.Range(0, Tasks).Select(t => Task.Run(() =>
        {
            for (var i = 0; i < WritesPerTask; i++)
            {
                var level = i % 2 == 0 ? ConCalLogLevel.Information : ConCalLogLevel.Error;
                reporter.Write(level, $"t{t}-i{i}-{payload}");
            }
        }));
        await Task.WhenAll(workers);

        var outLines = SplitLines(stdout.ToString());
        var errLines = SplitLines(stderr.ToString());

        outLines.Should().HaveCount(Tasks * WritesPerTask / 2);
        errLines.Should().HaveCount(Tasks * WritesPerTask / 2);

        var expectedOut = new HashSet<string>();
        var expectedErr = new HashSet<string>();
        for (var t = 0; t < Tasks; t++)
        {
            for (var i = 0; i < WritesPerTask; i++)
            {
                (i % 2 == 0 ? expectedOut : expectedErr).Add(
                    $"{(i % 2 == 0 ? "[INF]" : "[ERR]")} t{t}-i{i}-{payload}");
            }
        }

        outLines.Should().BeEquivalentTo(expectedOut);
        errLines.Should().BeEquivalentTo(expectedErr);
    }

    private static string[] SplitLines(string text)
    {
        text.Should().EndWith(Nl);
        return text[..^Nl.Length].Split(Nl);
    }

    private static string ExpectedTag(ConCalLogLevel level) => level switch
    {
        ConCalLogLevel.Trace => "[TRC]",
        ConCalLogLevel.Debug => "[DBG]",
        ConCalLogLevel.Information => "[INF]",
        ConCalLogLevel.Warning => "[WRN]",
        ConCalLogLevel.Error => "[ERR]",
        ConCalLogLevel.Critical => "[CRT]",
        _ => "[???]",
    };
}
