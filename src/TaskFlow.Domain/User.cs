namespace TaskFlow.Domain;

/// <summary>
/// A registered account. Credential format rules live in the Application layer;
/// the domain guarantees only presence of a username and a password hash.
/// </summary>
public sealed class User
{
    public Guid Id { get; }
    public string Username { get; }
    public string PasswordHash { get; }
    public DateTimeOffset CreatedAt { get; }

    private User(Guid id, string username, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    /// <summary>Creates a new user, validating invariants and generating its identity.</summary>
    public static User Create(string username, string passwordHash, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username must not be empty or whitespace.", nameof(username));
        }

        if (string.IsNullOrEmpty(passwordHash))
        {
            throw new ArgumentException("PasswordHash must not be empty.", nameof(passwordHash));
        }

        return new User(Guid.NewGuid(), username.Trim(), passwordHash, createdAt);
    }

    /// <summary>Materialises an existing user from a trusted database row, verbatim.</summary>
    public static User Rehydrate(Guid id, string username, string passwordHash, DateTimeOffset createdAt)
    {
        return new User(id, username, passwordHash, createdAt);
    }
}
