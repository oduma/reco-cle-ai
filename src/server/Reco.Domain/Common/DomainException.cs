namespace Reco.Domain.Common;

/// <summary>
/// Thrown when a domain invariant or business rule is violated.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Initializes a new instance with the given message.
    /// </summary>
    /// <param name="message">A description of the violated rule.</param>
    public DomainException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance with the given message and underlying cause.
    /// </summary>
    /// <param name="message">A description of the violated rule.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
