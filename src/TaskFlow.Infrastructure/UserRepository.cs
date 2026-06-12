using Npgsql;
using TaskFlow.Application;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure;

/// <summary>
/// Npgsql implementation of <see cref="IUserRepository"/> using hand-written,
/// parameterised SQL against the users table.
/// </summary>
public sealed class UserRepository : IUserRepository
{
    private const string Columns = "id, username, password_hash, created_at";

    private readonly NpgsqlDataSource _dataSource;

    public UserRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(
            $"SELECT {Columns} FROM users WHERE username = @username;");
        command.Parameters.AddWithValue("username", username);

        return await ReadSingleOrDefaultAsync(command, cancellationToken);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(
            $"SELECT {Columns} FROM users WHERE id = @id;");
        command.Parameters.AddWithValue("id", id);

        return await ReadSingleOrDefaultAsync(command, cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(
            "INSERT INTO users (id, username, password_hash, created_at) " +
            "VALUES (@id, @username, @passwordHash, @createdAt);");
        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("username", user.Username);
        command.Parameters.AddWithValue("passwordHash", user.PasswordHash);
        command.Parameters.AddWithValue("createdAt", user.CreatedAt.ToUniversalTime());

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // The service checks availability first, but a concurrent registration can still
            // hit the unique index (check-then-insert race). The id is a fresh Guid, so the
            // only realistic unique violation here is the username.
            throw new ConflictException($"Username '{user.Username}' is already taken.");
        }
    }

    private static async Task<User?> ReadSingleOrDefaultAsync(
        NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return User.Rehydrate(
            id: reader.GetGuid(0),
            username: reader.GetString(1),
            passwordHash: reader.GetString(2),
            createdAt: reader.GetFieldValue<DateTimeOffset>(3));
    }
}
