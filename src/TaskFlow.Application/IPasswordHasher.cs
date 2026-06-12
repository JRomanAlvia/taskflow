namespace TaskFlow.Application;

/// <summary>
/// Password hashing port. Synchronous by design: the BCrypt work factor is CPU-bound,
/// so a Task-returning signature would only fake asynchrony.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a raw password for storage.</summary>
    string Hash(string password);

    /// <summary>Checks a raw password against a stored hash.</summary>
    bool Verify(string password, string passwordHash);
}
