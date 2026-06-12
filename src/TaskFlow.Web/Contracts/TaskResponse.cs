using TaskFlow.Domain;

namespace TaskFlow.Web.Contracts;

/// <summary>
/// Task JSON shape: { id, title, description, status, dueDate, createdAt, updatedAt },
/// with status serialised as the contract string (Pending | InProgress | Done).
/// </summary>
public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static TaskResponse From(TaskItem task) => new(
        task.Id, task.Title, task.Description, task.Status,
        task.DueDate, task.CreatedAt, task.UpdatedAt);
}
