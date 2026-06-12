namespace TaskFlow.Application;

/// <summary>
/// Signals that the request conflicts with existing state (e.g. a username that is
/// already taken). The Web layer maps this to a 409 response.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
