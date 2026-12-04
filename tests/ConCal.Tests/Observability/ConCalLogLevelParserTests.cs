using ConCal.Observability;

namespace ConCal.Tests.Observability;

public sealed class ConCalLogLevelParserTests
{
    [Theory]
    [InlineData("Trace", nameof(ConCalLogLevel.Trace))]
    [InlineData("  tRaCe ", nameof(ConCalLogLevel.Trace))]
    [InlineData("Debug", nameof(ConCalLogLevel.Debug))]
    [InlineData("\tDEBUG\n", nameof(ConCalLogLevel.Debug))]
    [InlineData("Information", nameof(ConCalLogLevel.Information))]
    [InlineData(" information ", nameof(ConCalLogLevel.Information))]
    [InlineData("Warning", nameof(ConCalLogLevel.Warning))]
    [InlineData("  WaRnInG", nameof(ConCalLogLevel.Warning))]
    [InlineData("Error", nameof(ConCalLogLevel.Error))]
    [InlineData("error  ", nameof(ConCalLogLevel.Error))]
    [InlineData("Critical", nameof(ConCalLogLevel.Critical))]
    [InlineData(" CRITICAL ", nameof(ConCalLogLevel.Critical))]
    [InlineData("None", nameof(ConCalLogLevel.None))]
    [InlineData(" nOnE\t", nameof(ConCalLogLevel.None))]
    // The enum is internal, so the expected level travels as its name (theory parameters must be public types).
    public void Parse_KnownLevel_IsCaseInsensitiveAndTrimmed(string value, string expected)
    {
        ConCalLogLevelParser.Parse(value).Should().Be(Enum.Parse<ConCalLogLevel>(expected));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Verbose")]
    [InlineData("Info")]
    [InlineData("3")]
    [InlineData("Trace,Debug")]
    public void Parse_UnknownLevel_Throws(string value)
    {
        var act = () => ConCalLogLevelParser.Parse(value);

        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Fact]
    public void Parse_Null_Throws()
    {
        var act = () => ConCalLogLevelParser.Parse(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Fact]
    public void ConCalLogLevel_DeclarationOrderDefinesSeverity()
    {
        Enum.GetValues<ConCalLogLevel>().Should().Equal(
            ConCalLogLevel.Trace,
            ConCalLogLevel.Debug,
            ConCalLogLevel.Information,
            ConCalLogLevel.Warning,
            ConCalLogLevel.Error,
            ConCalLogLevel.Critical,
            ConCalLogLevel.None);
        Enum.GetValues<ConCalLogLevel>().Should().BeInAscendingOrder();
    }
}
