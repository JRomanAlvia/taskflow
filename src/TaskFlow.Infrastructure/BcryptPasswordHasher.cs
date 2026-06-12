using BCrypt.Net;
using TaskFlow.Application;

namespace TaskFlow.Infrastructure;

/// <summary>
/// BCrypt implementation of <see cref="IPasswordHasher"/> (BCrypt.Net-Next).
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    /// <summary>
    /// Explicit cost so new hashes match the cost-12 seed hashes in db/init/02-seed.sql
    /// and survive a library default change.
    /// </summary>
    private const int WorkFactor = 12;

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string passwordHash)
    {
        // Null arguments are a programming error, not a failed login: surface them
        // (500 via the global handler) instead of letting the malformed-hash catch
        // below swallow BCrypt's ArgumentNullException into a silent 401.
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(passwordHash);

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (Exception ex) when (ex is SaltParseException or ArgumentException)
        {
            // BCrypt.Net-Next signals a malformed stored hash inconsistently: an invalid
            // salt revision throws SaltParseException, while a truncated value leaks a raw
            // ArgumentOutOfRangeException from string slicing — hence the family catch.
            // A stored value that is not a BCrypt hash can never match a password.
            // Returning false keeps a corrupt row an authentication failure (generic
            // 401 at login) rather than a 500.
            return false;
        }
    }
}
