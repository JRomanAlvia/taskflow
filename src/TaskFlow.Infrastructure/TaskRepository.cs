using Npgsql;
using TaskFlow.Application;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure;

/// <summary>
/// Npgsql implementation of <see cref="ITaskRepository"/> using hand-written,
/// parameterised SQL against the tasks table. Every read, update, and delete is
/// scoped by user_id so another user's task is indistinguishable from a missing one.
/// </summary>
public sealed class TaskRepository : ITaskRepository
{
    private const string Columns = "id, user_id, title, description, status, due_date, created_at, updated_at";

    private readonly NpgsqlDataSource _dataSource;

    public TaskRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<TaskItem?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(
            $"SELECT {Columns} FROM tasks WHERE id = @id AND user_id = @userId;");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadTask(reader) : null;
    }

    public async Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Demo-sensible, deterministic order: most urgent due date first, undated tasks
        // last; ties (and the undated block) fall back to creation time, then id.
        await using var command = _dataSource.CreateCommand(
            $"SELECT {Columns} FROM tasks WHERE user_id = @userId " +
            "ORDER BY due_date ASC NULLS LAST, created_at ASC, id ASC;");
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var tasks = new List<TaskItem>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(ReadTask(reader));
        }

        return tasks;
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(
            "INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at, updated_at) " +
            "VALUES (@id, @userId, @title, @description, @status, @dueDate, @createdAt, @updatedAt);");
        command.Parameters.AddWithValue("id", task.Id);
        command.Parameters.AddWithValue("userId", task.UserId);
        AddMutableFieldParameters(command, task);
        command.Parameters.AddWithValue("createdAt", task.CreatedAt.ToUniversalTime());

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(TaskItem task, CancellationToken cancellationToken)
    {
        // user_id in the WHERE clause is defense-in-depth: the service fetches the entity
        // user-scoped before updating, but the SQL must never trust that on its own.
        await using var command = _dataSource.CreateCommand(
            "UPDATE tasks SET title = @title, description = @description, status = @status, " +
            "due_date = @dueDate, updated_at = @updatedAt " +
            "WHERE id = @id AND user_id = @userId;");
        command.Parameters.AddWithValue("id", task.Id);
        command.Parameters.AddWithValue("userId", task.UserId);
        AddMutableFieldParameters(command, task);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await using var command = _dataSource.CreateCommand(
            "DELETE FROM tasks WHERE id = @id AND user_id = @userId;");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    /// <summary>Adds the parameters shared by INSERT and UPDATE: the mutable fields plus updated_at.</summary>
    private static void AddMutableFieldParameters(NpgsqlCommand command, TaskItem task)
    {
        command.Parameters.AddWithValue("title", task.Title);
        command.Parameters.AddWithValue("description", (object?)task.Description ?? DBNull.Value);
        // The status column's CHECK constraint matches the enum member names exactly.
        command.Parameters.AddWithValue("status", task.Status.ToString());
        // timestamptz accepts only offset-zero DateTimeOffsets; ToUniversalTime preserves the instant.
        command.Parameters.AddWithValue("dueDate", (object?)task.DueDate?.ToUniversalTime() ?? DBNull.Value);
        command.Parameters.AddWithValue("updatedAt", task.UpdatedAt.ToUniversalTime());
    }

    private static TaskItem ReadTask(NpgsqlDataReader reader)
    {
        return TaskItem.Rehydrate(
            id: reader.GetGuid(0),
            userId: reader.GetGuid(1),
            title: reader.GetString(2),
            description: reader.IsDBNull(3) ? null : reader.GetString(3),
            status: Enum.Parse<TaskItemStatus>(reader.GetString(4)),
            dueDate: reader.IsDBNull(5) ? null : reader.GetFieldValue<DateTimeOffset>(5),
            createdAt: reader.GetFieldValue<DateTimeOffset>(6),
            updatedAt: reader.GetFieldValue<DateTimeOffset>(7));
    }
}
