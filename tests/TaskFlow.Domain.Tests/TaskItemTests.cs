using FluentAssertions;

namespace TaskFlow.Domain.Tests;

public class TaskItemTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTimeOffset Timestamp = new(2026, 6, 12, 9, 30, 0, TimeSpan.Zero);

    private static TaskItem CreateValidTask() =>
        TaskItem.Create(UserId, "Write report", "Quarterly numbers", TaskItemStatus.Pending, Timestamp.AddDays(7), Timestamp);

    public class Create
    {
        [Fact]
        public void Sets_all_fields_and_generates_a_non_empty_id()
        {
            var dueDate = Timestamp.AddDays(7);

            var task = TaskItem.Create(UserId, "Write report", "Quarterly numbers", TaskItemStatus.Pending, dueDate, Timestamp);

            task.Id.Should().NotBeEmpty();
            task.UserId.Should().Be(UserId);
            task.Title.Should().Be("Write report");
            task.Description.Should().Be("Quarterly numbers");
            task.Status.Should().Be(TaskItemStatus.Pending);
            task.DueDate.Should().Be(dueDate);
            task.CreatedAt.Should().Be(Timestamp);
            task.UpdatedAt.Should().Be(Timestamp);
        }

        [Fact]
        public void Allows_null_description_and_null_due_date()
        {
            var task = TaskItem.Create(UserId, "Write report", null, TaskItemStatus.InProgress, null, Timestamp);

            task.Description.Should().BeNull();
            task.DueDate.Should().BeNull();
        }

        [Fact]
        public void Trims_the_title()
        {
            var task = TaskItem.Create(UserId, "  Write report  ", null, TaskItemStatus.Pending, null, Timestamp);

            task.Title.Should().Be("Write report");
        }

        [Fact]
        public void Generates_a_distinct_id_per_task()
        {
            var first = TaskItem.Create(UserId, "First", null, TaskItemStatus.Pending, null, Timestamp);
            var second = TaskItem.Create(UserId, "Second", null, TaskItemStatus.Pending, null, Timestamp);

            first.Id.Should().NotBe(second.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Rejects_a_missing_or_whitespace_title(string? title)
        {
            var act = () => TaskItem.Create(UserId, title!, null, TaskItemStatus.Pending, null, Timestamp);

            act.Should().Throw<ArgumentException>().WithParameterName("title");
        }

        [Fact]
        public void Rejects_an_empty_user_id()
        {
            var act = () => TaskItem.Create(Guid.Empty, "Write report", null, TaskItemStatus.Pending, null, Timestamp);

            act.Should().Throw<ArgumentException>().WithParameterName("userId");
        }
    }

    public class Update
    {
        [Fact]
        public void Replaces_title_description_status_and_due_date_and_bumps_UpdatedAt()
        {
            var task = CreateValidTask();
            var later = Timestamp.AddHours(2);
            var newDueDate = Timestamp.AddDays(14);

            task.Update("Send report", "Final numbers", TaskItemStatus.Done, newDueDate, later);

            task.Title.Should().Be("Send report");
            task.Description.Should().Be("Final numbers");
            task.Status.Should().Be(TaskItemStatus.Done);
            task.DueDate.Should().Be(newDueDate);
            task.UpdatedAt.Should().Be(later);
        }

        [Fact]
        public void Leaves_id_user_id_and_CreatedAt_unchanged()
        {
            var task = CreateValidTask();
            var originalId = task.Id;

            task.Update("Send report", null, TaskItemStatus.Done, null, Timestamp.AddHours(2));

            task.Id.Should().Be(originalId);
            task.UserId.Should().Be(UserId);
            task.CreatedAt.Should().Be(Timestamp);
        }

        [Fact]
        public void Can_clear_description_and_due_date()
        {
            var task = CreateValidTask();

            task.Update("Write report", null, TaskItemStatus.Pending, null, Timestamp.AddHours(1));

            task.Description.Should().BeNull();
            task.DueDate.Should().BeNull();
        }

        [Fact]
        public void Trims_the_title()
        {
            var task = CreateValidTask();

            task.Update("  Send report  ", null, TaskItemStatus.Done, null, Timestamp.AddHours(1));

            task.Title.Should().Be("Send report");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Rejects_a_missing_or_whitespace_title_and_leaves_the_task_unchanged(string? title)
        {
            var task = CreateValidTask();

            var act = () => task.Update(title!, "changed", TaskItemStatus.Done, null, Timestamp.AddHours(1));

            act.Should().Throw<ArgumentException>().WithParameterName("title");
            task.Title.Should().Be("Write report");
            task.Description.Should().Be("Quarterly numbers");
            task.Status.Should().Be(TaskItemStatus.Pending);
            task.UpdatedAt.Should().Be(Timestamp);
        }
    }

    public class Rehydrate
    {
        [Fact]
        public void Preserves_all_values_verbatim()
        {
            var id = Guid.NewGuid();
            var dueDate = Timestamp.AddDays(3);
            var updatedAt = Timestamp.AddHours(5);

            var task = TaskItem.Rehydrate(
                id, UserId, "  stored as-is  ", "stored description",
                TaskItemStatus.InProgress, dueDate, Timestamp, updatedAt);

            task.Id.Should().Be(id);
            task.UserId.Should().Be(UserId);
            task.Title.Should().Be("  stored as-is  ", "a trusted database row must not be re-normalised");
            task.Description.Should().Be("stored description");
            task.Status.Should().Be(TaskItemStatus.InProgress);
            task.DueDate.Should().Be(dueDate);
            task.CreatedAt.Should().Be(Timestamp);
            task.UpdatedAt.Should().Be(updatedAt);
        }
    }
}
