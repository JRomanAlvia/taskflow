using TaskFlow.Domain;

namespace TaskFlow.Application;

/// <summary>
/// Task CRUD use cases. Every operation is scoped to the calling user's id, so tasks
/// owned by other users surface as not found. Throws <see cref="ValidationException"/>
/// for invalid input and <see cref="NotFoundException"/> for missing or not-owned tasks.
/// </summary>
public sealed class TaskService
{
    private readonly ITaskRepository _repository;
    private readonly TimeProvider _clock;

    public TaskService(ITaskRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<TaskItem> CreateAsync(Guid userId, TaskWriteCommand command, CancellationToken cancellationToken)
    {
        Validate(command);

        var task = TaskItem.Create(
            userId, command.Title, command.Description, command.Status, command.DueDate, _clock.GetUtcNow());
        await _repository.AddAsync(task, cancellationToken);
        return task;
    }

    public async Task<TaskItem> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        return await _repository.GetByIdAsync(id, userId, cancellationToken)
            ?? throw TaskNotFound(id);
    }

    public Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _repository.ListAsync(userId, cancellationToken);
    }

    public async Task<TaskItem> UpdateAsync(Guid id, Guid userId, TaskWriteCommand command, CancellationToken cancellationToken)
    {
        Validate(command);

        var task = await _repository.GetByIdAsync(id, userId, cancellationToken)
            ?? throw TaskNotFound(id);
        task.Update(command.Title, command.Description, command.Status, command.DueDate, _clock.GetUtcNow());
        await _repository.UpdateAsync(task, cancellationToken);
        return task;
    }

    public async Task DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var deleted = await _repository.DeleteAsync(id, userId, cancellationToken);
        if (!deleted)
        {
            throw TaskNotFound(id);
        }
    }

    /// <summary>
    /// Rejects invalid input before any Domain or repository call, so the Domain's
    /// ArgumentExceptions never leak out of the Application layer for user input.
    /// </summary>
    private static void Validate(TaskWriteCommand command)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(command.Title))
        {
            errors["title"] = ["Title is required."];
        }

        if (!Enum.IsDefined(command.Status))
        {
            errors["status"] = [$"Status must be one of: {string.Join(", ", Enum.GetNames<TaskItemStatus>())}."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static NotFoundException TaskNotFound(Guid id)
    {
        return new NotFoundException($"Task '{id}' was not found.");
    }
}
