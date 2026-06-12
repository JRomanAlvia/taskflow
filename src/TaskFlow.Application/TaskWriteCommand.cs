using TaskFlow.Domain;

namespace TaskFlow.Application;

/// <summary>
/// Write shape shared by task creation (POST) and full replacement (PUT),
/// mirroring the API body { title, description?, status, dueDate? }.
/// </summary>
public sealed record TaskWriteCommand(
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTimeOffset? DueDate);
