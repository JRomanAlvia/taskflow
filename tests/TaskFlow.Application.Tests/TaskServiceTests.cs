using FluentAssertions;
using NSubstitute;
using TaskFlow.Domain;

namespace TaskFlow.Application.Tests;

public class TaskServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 12, 9, 30, 0, TimeSpan.Zero);

    private readonly Guid _userId = Guid.NewGuid();
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;
    private readonly ITaskRepository _repository = Substitute.For<ITaskRepository>();
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(Now);
        _service = new TaskService(_repository, clock);
    }

    private static TaskWriteCommand ValidCommand() => new(
        Title: "  Write the report  ",
        Description: "Quarterly numbers",
        Status: TaskItemStatus.InProgress,
        DueDate: new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));

    private TaskItem ExistingTask() => TaskItem.Rehydrate(
        Guid.NewGuid(),
        _userId,
        "Existing title",
        "Existing description",
        TaskItemStatus.Pending,
        dueDate: null,
        createdAt: Now.AddDays(-2),
        updatedAt: Now.AddDays(-1));

    // ---- Create ----

    [Fact]
    public async Task CreateAsync_persists_and_returns_a_task_built_from_the_command()
    {
        var command = ValidCommand();

        var result = await _service.CreateAsync(_userId, command, _ct);

        result.UserId.Should().Be(_userId);
        result.Title.Should().Be("Write the report", "the service must store the trimmed title");
        result.Description.Should().Be(command.Description);
        result.Status.Should().Be(command.Status);
        result.DueDate.Should().Be(command.DueDate);
        result.CreatedAt.Should().Be(Now);
        result.UpdatedAt.Should().Be(Now);
        await _repository.Received(1).AddAsync(result, _ct);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_with_a_missing_title_throws_a_validation_error_and_does_not_persist(string? title)
    {
        var command = ValidCommand() with { Title = title! };

        var act = () => _service.CreateAsync(_userId, command, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey("title");
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateAsync_with_an_undefined_status_throws_a_validation_error_and_does_not_persist()
    {
        var command = ValidCommand() with { Status = (TaskItemStatus)99 };

        var act = () => _service.CreateAsync(_userId, command, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey("status");
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateAsync_reports_all_invalid_fields_in_a_single_error()
    {
        var command = ValidCommand() with { Title = " ", Status = (TaskItemStatus)99 };

        var act = () => _service.CreateAsync(_userId, command, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKeys("title", "status");
    }

    // ---- Get ----

    [Fact]
    public async Task GetByIdAsync_returns_the_task_the_repository_finds_for_the_calling_user()
    {
        var task = ExistingTask();
        _repository.GetByIdAsync(task.Id, _userId, _ct).Returns(task);

        var result = await _service.GetByIdAsync(task.Id, _userId, _ct);

        result.Should().BeSameAs(task);
        await _repository.Received(1).GetByIdAsync(task.Id, _userId, _ct);
    }

    [Fact]
    public async Task GetByIdAsync_throws_not_found_when_the_task_is_missing_or_owned_by_another_user()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId, _ct).Returns((TaskItem?)null);

        var act = () => _service.GetByIdAsync(id, _userId, _ct);

        await act.Should().ThrowAsync<NotFoundException>();
        // The lookup must be scoped to the caller's id: another user's task looks missing.
        await _repository.Received(1).GetByIdAsync(id, _userId, _ct);
    }

    // ---- List ----

    [Fact]
    public async Task ListAsync_returns_the_tasks_the_repository_holds_for_the_calling_user()
    {
        IReadOnlyList<TaskItem> tasks = [ExistingTask(), ExistingTask()];
        _repository.ListAsync(_userId, _ct).Returns(tasks);

        var result = await _service.ListAsync(_userId, _ct);

        result.Should().BeSameAs(tasks);
        await _repository.Received(1).ListAsync(_userId, _ct);
    }

    // ---- Update ----

    [Fact]
    public async Task UpdateAsync_replaces_the_writable_fields_bumps_UpdatedAt_and_persists()
    {
        var task = ExistingTask();
        var originalCreatedAt = task.CreatedAt;
        _repository.GetByIdAsync(task.Id, _userId, _ct).Returns(task);
        var command = ValidCommand();

        var result = await _service.UpdateAsync(task.Id, _userId, command, _ct);

        result.Should().BeSameAs(task);
        result.Title.Should().Be("Write the report", "the service must store the trimmed title");
        result.Description.Should().Be(command.Description);
        result.Status.Should().Be(command.Status);
        result.DueDate.Should().Be(command.DueDate);
        result.UpdatedAt.Should().Be(Now);
        result.CreatedAt.Should().Be(originalCreatedAt);
        await _repository.Received(1).UpdateAsync(task, _ct);
    }

    [Fact]
    public async Task UpdateAsync_throws_not_found_when_the_task_is_missing_or_owned_by_another_user()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId, _ct).Returns((TaskItem?)null);

        var act = () => _service.UpdateAsync(id, _userId, ValidCommand(), _ct);

        await act.Should().ThrowAsync<NotFoundException>();
        await _repository.Received(1).GetByIdAsync(id, _userId, _ct);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UpdateAsync_with_a_missing_title_throws_a_validation_error_without_touching_the_repository(string? title)
    {
        var command = ValidCommand() with { Title = title! };

        var act = () => _service.UpdateAsync(Guid.NewGuid(), _userId, command, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey("title");
        await _repository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default, default);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task UpdateAsync_with_an_undefined_status_throws_a_validation_error_without_touching_the_repository()
    {
        var command = ValidCommand() with { Status = (TaskItemStatus)99 };

        var act = () => _service.UpdateAsync(Guid.NewGuid(), _userId, command, _ct);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKey("status");
        await _repository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default, default);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    // ---- Delete ----

    [Fact]
    public async Task DeleteAsync_deletes_the_task_scoped_to_the_calling_user()
    {
        var id = Guid.NewGuid();
        _repository.DeleteAsync(id, _userId, _ct).Returns(true);

        await _service.DeleteAsync(id, _userId, _ct);

        await _repository.Received(1).DeleteAsync(id, _userId, _ct);
    }

    [Fact]
    public async Task DeleteAsync_throws_not_found_when_the_task_is_missing_or_owned_by_another_user()
    {
        var id = Guid.NewGuid();
        _repository.DeleteAsync(id, _userId, _ct).Returns(false);

        var act = () => _service.DeleteAsync(id, _userId, _ct);

        await act.Should().ThrowAsync<NotFoundException>();
        await _repository.Received(1).DeleteAsync(id, _userId, _ct);
    }
}
