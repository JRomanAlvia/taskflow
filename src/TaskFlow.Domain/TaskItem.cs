namespace TaskFlow.Domain;

/// <summary>
/// A task owned by a single user. State changes only through behaviour methods.
/// </summary>
public sealed class TaskItem
{
    public Guid Id { get; }
    public Guid UserId { get; }
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private TaskItem(
        Guid id,
        Guid userId,
        string title,
        string? description,
        TaskItemStatus status,
        DateTimeOffset? dueDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        Id = id;
        UserId = userId;
        Title = title;
        Description = description;
        Status = status;
        DueDate = dueDate;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    /// <summary>Creates a new task, validating invariants and generating its identity.</summary>
    public static TaskItem Create(
        Guid userId,
        string title,
        string? description,
        TaskItemStatus status,
        DateTimeOffset? dueDate,
        DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId must not be empty.", nameof(userId));
        }

        return new TaskItem(
            Guid.NewGuid(), userId, ValidateTitle(title), description, status, dueDate, createdAt, createdAt);
    }

    /// <summary>Materialises an existing task from a trusted database row, verbatim.</summary>
    public static TaskItem Rehydrate(
        Guid id,
        Guid userId,
        string title,
        string? description,
        TaskItemStatus status,
        DateTimeOffset? dueDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        return new TaskItem(id, userId, title, description, status, dueDate, createdAt, updatedAt);
    }

    /// <summary>Replaces title, description, status, and due date, and bumps UpdatedAt.</summary>
    public void Update(
        string title,
        string? description,
        TaskItemStatus status,
        DateTimeOffset? dueDate,
        DateTimeOffset updatedAt)
    {
        Title = ValidateTitle(title);
        Description = description;
        Status = status;
        DueDate = dueDate;
        UpdatedAt = updatedAt;
    }

    private static string ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title must not be empty or whitespace.", nameof(title));
        }

        return title.Trim();
    }
}
