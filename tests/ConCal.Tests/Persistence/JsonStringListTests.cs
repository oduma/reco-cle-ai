using ConCal.Persistence;

namespace ConCal.Tests.Persistence;

public sealed class JsonStringListTests
{
    [Fact]
    public void Serialize_EmptyList_ReturnsEmptyJsonArray()
    {
        JsonStringList.Serialize([]).Should().Be("[]");
    }

    [Fact]
    public void Serialize_SingleItem_ReturnsOneElementArray()
    {
        JsonStringList.Serialize(["Miles Davis"]).Should().Be("[\"Miles Davis\"]");
    }

    [Fact]
    public void Serialize_Unicode_IsStoredReadable()
    {
        JsonStringList.Serialize(["Björk", "Sigur Rós", "坂本龍一"])
            .Should().Be("[\"Björk\",\"Sigur Rós\",\"坂本龍一\"]");
    }

    [Theory]
    [InlineData]
    [InlineData("Miles Davis")]
    [InlineData("Björk", "Sigur Rós", "坂本龍一")]
    [InlineData("z", "a", "m", "a")]
    [InlineData("quote \" backslash \\ tab \t", "")]
    public void RoundTrip_PreservesValuesAndOrder(params string[] values)
    {
        var json = JsonStringList.Serialize(values);

        JsonStringList.Deserialize(json).Should().Equal(values);
    }

    [Fact]
    public void Deserialize_EmptyArray_ReturnsEmptyList()
    {
        JsonStringList.Deserialize("[]").Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_NullLiteral_ThrowsInvalidOperationException()
    {
        var act = () => JsonStringList.Deserialize("null");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Deserialize_NullElement_ThrowsInvalidOperationException()
    {
        var act = () => JsonStringList.Deserialize("[\"a\",null]");

        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("[")]
    [InlineData("not json")]
    [InlineData("{\"a\":1}")]
    [InlineData("[1,2]")]
    [InlineData("[] trailing")]
    public void Deserialize_MalformedJson_ThrowsInvalidOperationExceptionWrappingJsonException(string json)
    {
        var act = () => JsonStringList.Deserialize(json);

        act.Should().Throw<InvalidOperationException>()
            .WithInnerException<System.Text.Json.JsonException>();
    }
}
