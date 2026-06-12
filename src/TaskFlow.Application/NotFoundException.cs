namespace TaskFlow.Application;

/// <summary>
/// Signals that a requested resource does not exist or is not owned by the caller.
/// The Web layer maps this to a 404 response; per the contract, "not owned" is
/// deliberately indistinguishable from "missing".
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }
}
