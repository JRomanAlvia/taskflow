using TaskFlow.Application;
using TaskFlow.Domain;

namespace TaskFlow.Web.Contracts;

/// <summary>
/// Body shape for POST /api/tasks and PUT /api/tasks/{id}:
/// { title, description?, status, dueDate? }. Status binds from the contract's enum
/// strings via JsonStringEnumConverter; an unknown string is rejected by model binding
/// as a 400. Title and status are nullable so presence rules surface through the
/// Application layer's camelCase validation errors rather than MVC's implicit [Required].
/// </summary>
public sealed record TaskWriteRequest(
    string? Title,
    string? Description,
    TaskItemStatus? Status,
    DateTimeOffset? DueDate)
{
    /// <summary>
    /// An absent status maps to an out-of-range value so the Application layer reports
    /// it through its single "status" validation rule; an absent title flows through
    /// as-is for the "title" rule.
    /// </summary>
    public TaskWriteCommand ToCommand() =>
        new(Title!, Description, Status ?? (TaskItemStatus)(-1), DueDate);
}
