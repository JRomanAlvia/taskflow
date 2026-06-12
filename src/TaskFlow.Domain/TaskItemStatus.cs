namespace TaskFlow.Domain;

/// <summary>
/// Lifecycle state of a task. Member names are stored as text in the database
/// and exchanged with the API as strings, so they must match the contract exactly.
/// </summary>
public enum TaskItemStatus
{
    Pending,
    InProgress,
    Done
}
