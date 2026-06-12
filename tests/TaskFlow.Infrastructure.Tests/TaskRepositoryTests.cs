using FluentAssertions;
using TaskFlow.Domain;

namespace TaskFlow.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public class TaskRepositoryTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly TaskRepository _repository;
    private readonly UserRepository _userRepository;

    public TaskRepositoryTests(PostgresFixture fixture)
    {
        _repository = new TaskRepository(fixture.DataSource);
        _userRepository = new UserRepository(fixture.DataSource);
    }

    [Fact]
    public async Task Add_then_get_by_id_round_trips_every_field()
    {
        var userId = await CreateUserAsync();
        // Microsecond-precision values round-trip timestamptz exactly (Postgres stores 1 µs,
        // DateTimeOffset 100 ns ticks — finer-grained values would be truncated by the database).
        var task = TaskItem.Rehydrate(
            Guid.NewGuid(),
            userId,
            "Write integration tests",
            "Cover every column of the tasks table.",
            TaskItemStatus.InProgress,
            dueDate: DateTimeOffset.Parse("2026-07-01T17:00:00.654321+00:00"),
            createdAt: DateTimeOffset.Parse("2026-06-12T09:30:15.123456+00:00"),
            updatedAt: DateTimeOffset.Parse("2026-06-12T10:45:00.999999+00:00"));

        await _repository.AddAsync(task, Ct);
        var found = await _repository.GetByIdAsync(task.Id, userId, Ct);

        found.Should().NotBeNull();
        found!.Id.Should().Be(task.Id);
        found.UserId.Should().Be(userId);
        found.Title.Should().Be(task.Title);
        found.Description.Should().Be(task.Description);
        found.Status.Should().Be(TaskItemStatus.InProgress);
        found.DueDate.Should().Be(task.DueDate);
        found.CreatedAt.Should().Be(task.CreatedAt);
        found.UpdatedAt.Should().Be(task.UpdatedAt);
    }

    [Fact]
    public async Task Add_then_get_by_id_round_trips_null_description_and_null_due_date()
    {
        var userId = await CreateUserAsync();
        var task = NewTask(userId, description: null, dueDate: null);

        await _repository.AddAsync(task, Ct);
        var found = await _repository.GetByIdAsync(task.Id, userId, Ct);

        found.Should().NotBeNull();
        found!.Description.Should().BeNull();
        found.DueDate.Should().BeNull();
    }

    [Fact]
    public async Task Timestamps_come_back_as_utc_preserving_the_instant()
    {
        var userId = await CreateUserAsync();
        // A non-UTC offset: the repository must persist the same instant; Npgsql reads
        // timestamptz back as UTC (offset zero), so the offset itself is not preserved.
        var dueDateLocal = DateTimeOffset.Parse("2026-07-01T12:00:00.500000+02:00");
        var task = NewTask(userId, dueDate: dueDateLocal);

        await _repository.AddAsync(task, Ct);
        var found = await _repository.GetByIdAsync(task.Id, userId, Ct);

        found!.DueDate.Should().NotBeNull();
        found.DueDate!.Value.Offset.Should().Be(TimeSpan.Zero);
        found.DueDate.Value.Should().Be(dueDateLocal, "the instant survives even though the offset is normalised to UTC");
        found.DueDate.Value.UtcDateTime.Should().Be(dueDateLocal.UtcDateTime);
    }

    [Fact]
    public async Task Get_by_id_with_another_users_id_returns_null()
    {
        var ownerId = await CreateUserAsync();
        var otherUserId = await CreateUserAsync();
        var task = NewTask(ownerId);
        await _repository.AddAsync(task, Ct);

        var found = await _repository.GetByIdAsync(task.Id, otherUserId, Ct);

        found.Should().BeNull();
    }

    [Fact]
    public async Task Get_by_id_returns_null_for_unknown_id()
    {
        var userId = await CreateUserAsync();

        var found = await _repository.GetByIdAsync(Guid.NewGuid(), userId, Ct);

        found.Should().BeNull();
    }

    [Fact]
    public async Task List_returns_only_the_callers_tasks_ordered_by_due_date_nulls_last_then_created_at()
    {
        var userId = await CreateUserAsync();
        var otherUserId = await CreateUserAsync();

        var dueLater = NewTask(userId, title: "due later",
            dueDate: DateTimeOffset.Parse("2026-07-20T00:00:00+00:00"),
            createdAt: DateTimeOffset.Parse("2026-06-01T00:00:00+00:00"));
        var dueSooner = NewTask(userId, title: "due sooner",
            dueDate: DateTimeOffset.Parse("2026-06-15T00:00:00+00:00"),
            createdAt: DateTimeOffset.Parse("2026-06-02T00:00:00+00:00"));
        var undatedOlder = NewTask(userId, title: "undated older",
            dueDate: null,
            createdAt: DateTimeOffset.Parse("2026-06-03T00:00:00+00:00"));
        var undatedNewer = NewTask(userId, title: "undated newer",
            dueDate: null,
            createdAt: DateTimeOffset.Parse("2026-06-04T00:00:00+00:00"));
        var someoneElses = NewTask(otherUserId, title: "someone else's");

        // Insert out of order to prove the ordering comes from the query, not insertion.
        await _repository.AddAsync(undatedNewer, Ct);
        await _repository.AddAsync(dueLater, Ct);
        await _repository.AddAsync(someoneElses, Ct);
        await _repository.AddAsync(undatedOlder, Ct);
        await _repository.AddAsync(dueSooner, Ct);

        var list = await _repository.ListAsync(userId, Ct);

        list.Should().HaveCount(4);
        list.Select(t => t.Id).Should().ContainInOrder(
            dueSooner.Id, dueLater.Id, undatedOlder.Id, undatedNewer.Id);
        list.Should().OnlyContain(t => t.UserId == userId);
    }

    [Fact]
    public async Task List_returns_empty_for_a_user_with_no_tasks()
    {
        var userId = await CreateUserAsync();

        var list = await _repository.ListAsync(userId, Ct);

        list.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_persists_all_mutable_fields_and_updated_at()
    {
        var userId = await CreateUserAsync();
        var task = NewTask(userId, description: null, dueDate: null);
        await _repository.AddAsync(task, Ct);

        var newDueDate = DateTimeOffset.Parse("2026-08-01T09:00:00.111111+00:00");
        var newUpdatedAt = DateTimeOffset.Parse("2026-06-13T14:00:00.222222+00:00");
        task.Update("Updated title", "Now with a description.", TaskItemStatus.Done, newDueDate, newUpdatedAt);
        await _repository.UpdateAsync(task, Ct);

        var found = await _repository.GetByIdAsync(task.Id, userId, Ct);
        found.Should().NotBeNull();
        found!.Title.Should().Be("Updated title");
        found.Description.Should().Be("Now with a description.");
        found.Status.Should().Be(TaskItemStatus.Done);
        found.DueDate.Should().Be(newDueDate);
        found.UpdatedAt.Should().Be(newUpdatedAt);
        found.CreatedAt.Should().Be(task.CreatedAt, "create timestamp is immutable");
    }

    [Fact]
    public async Task Update_scoped_to_a_different_user_leaves_the_row_unchanged()
    {
        var ownerId = await CreateUserAsync();
        var attackerId = await CreateUserAsync();
        var task = NewTask(ownerId, title: "Original title");
        await _repository.AddAsync(task, Ct);

        // Defense-in-depth proof: same task id, but the entity carries another user's id —
        // the UPDATE's WHERE clause must filter on user_id and touch nothing.
        var forged = TaskItem.Rehydrate(
            task.Id, attackerId, "Hijacked title", "Hijacked", TaskItemStatus.Done,
            null, task.CreatedAt, DateTimeOffset.UtcNow);
        await _repository.UpdateAsync(forged, Ct);

        var found = await _repository.GetByIdAsync(task.Id, ownerId, Ct);
        found.Should().NotBeNull();
        found!.Title.Should().Be("Original title");
        found.Status.Should().Be(task.Status);
        found.UpdatedAt.Should().Be(task.UpdatedAt);
    }

    [Fact]
    public async Task Delete_returns_true_and_removes_the_row()
    {
        var userId = await CreateUserAsync();
        var task = NewTask(userId);
        await _repository.AddAsync(task, Ct);

        var deleted = await _repository.DeleteAsync(task.Id, userId, Ct);

        deleted.Should().BeTrue();
        (await _repository.GetByIdAsync(task.Id, userId, Ct)).Should().BeNull();
    }

    [Fact]
    public async Task Delete_returns_false_for_unknown_id()
    {
        var userId = await CreateUserAsync();

        var deleted = await _repository.DeleteAsync(Guid.NewGuid(), userId, Ct);

        deleted.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_with_another_users_id_returns_false_and_keeps_the_row()
    {
        var ownerId = await CreateUserAsync();
        var otherUserId = await CreateUserAsync();
        var task = NewTask(ownerId);
        await _repository.AddAsync(task, Ct);

        var deleted = await _repository.DeleteAsync(task.Id, otherUserId, Ct);

        deleted.Should().BeFalse();
        (await _repository.GetByIdAsync(task.Id, ownerId, Ct)).Should().NotBeNull();
    }

    private async Task<Guid> CreateUserAsync()
    {
        var user = User.Create($"user-{Guid.NewGuid():N}", "hash", DateTimeOffset.UtcNow);
        await _userRepository.AddAsync(user, Ct);
        return user.Id;
    }

    private static TaskItem NewTask(
        Guid userId,
        string title = "A task",
        string? description = "A description",
        TaskItemStatus status = TaskItemStatus.Pending,
        DateTimeOffset? dueDate = null,
        DateTimeOffset? createdAt = null)
    {
        var created = createdAt ?? DateTimeOffset.Parse("2026-06-12T08:00:00.000001+00:00");
        return TaskItem.Rehydrate(
            Guid.NewGuid(), userId, title, description, status, dueDate, created, created);
    }
}
