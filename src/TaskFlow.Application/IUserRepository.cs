using TaskFlow.Domain;

namespace TaskFlow.Application;

/// <summary>Persistence port for user accounts.</summary>
public interface IUserRepository
{
    /// <summary>Returns the user with the given username, or null when none exists.</summary>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken);

    /// <summary>Returns the user with the given id, or null when none exists.</summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Persists a new user.</summary>
    Task AddAsync(User user, CancellationToken cancellationToken);
}
