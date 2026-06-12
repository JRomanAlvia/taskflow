using TaskFlow.Domain;

namespace TaskFlow.Application;

/// <summary>
/// Persistence port for tasks. Every read and delete is scoped by the owning user's id,
/// so a task belonging to another user is indistinguishable from a missing one.
/// </summary>
public interface ITaskRepository
{
    /// <summary>Returns the task with the given id owned by the user, or null when missing or not owned.</summary>
    Task<TaskItem?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    /// <summary>Returns all tasks owned by the user.</summary>
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Persists a new task.</summary>
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>Persists the current state of an existing, already user-scoped task.</summary>
    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>Deletes the task with the given id owned by the user. Returns false when missing or not owned.</summary>
    Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken);
}
