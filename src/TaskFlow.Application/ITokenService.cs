using TaskFlow.Domain;

namespace TaskFlow.Application;

/// <summary>Authentication token port. Infrastructure implements it as a JWT issuer.</summary>
public interface ITokenService
{
    /// <summary>Creates a signed token asserting the given user's identity.</summary>
    string CreateToken(User user);
}
