namespace CqrsDemo.Domain.Common;

/// <summary>
/// Thrown when a business rule is broken, for example "price must be greater than zero".
/// The API turns this into an HTTP 400 so the caller sees the rule that failed.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
