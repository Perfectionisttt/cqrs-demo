namespace CqrsDemo.Application.Common.Exceptions;

/// <summary>Thrown when a handler is asked for something that does not exist. The API turns it into a 404.</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
