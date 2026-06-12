namespace TaskFlow.Application;

/// <summary>
/// Signals an authentication failure. The Web layer maps this to a 401 response.
/// Per the contract the message is generic: an unknown username and a wrong password
/// are deliberately indistinguishable.
/// </summary>
public sealed class UnauthorizedException : Exception
{
    public UnauthorizedException(string message)
        : base(message)
    {
    }
}
