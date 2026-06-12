using FluentAssertions;

namespace TaskFlow.Domain.Tests;

public class TaskItemStatusTests
{
    [Fact]
    public void Members_match_the_contract_status_strings_exactly()
    {
        Enum.GetNames<TaskItemStatus>().Should().Equal(
            new[] { "Pending", "InProgress", "Done" },
            "the database stores statuses as text, so the enum names are the contract");
    }
}
