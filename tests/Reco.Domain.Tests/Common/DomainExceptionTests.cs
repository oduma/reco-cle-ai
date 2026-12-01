using Reco.Domain.Common;

namespace Reco.Domain.Tests.Common;

public class DomainExceptionTests
{
    [Fact]
    public void Constructor_WithMessage_PreservesMessage()
    {
        var exception = new DomainException("Invariant violated.");

        exception.Message.Should().Be("Invariant violated.");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithMessageAndInnerException_PreservesBoth()
    {
        var inner = new InvalidOperationException("root cause");

        var exception = new DomainException("Invariant violated.", inner);

        exception.Message.Should().Be("Invariant violated.");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void DomainException_DerivesFromException()
    {
        var exception = new DomainException("Invariant violated.");

        exception.Should().BeAssignableTo<Exception>();
    }

    [Fact]
    public void DomainException_CanBeThrownAndCaught()
    {
        Action act = () => throw new DomainException("Invariant violated.");

        act.Should().Throw<DomainException>().WithMessage("Invariant violated.");
    }
}
