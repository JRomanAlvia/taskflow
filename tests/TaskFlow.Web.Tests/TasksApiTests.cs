using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TaskFlow.Domain;

namespace TaskFlow.Web.Tests;

public sealed class TasksApiTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 6, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Due = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly TaskFlowApiFactory _factory = new();
    private readonly User _user = User.Rehydrate(Guid.NewGuid(), "alice", "irrelevant-hash", Now);

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task List_returns_200_with_the_current_users_tasks()
    {
        var tasks = new[]
        {
            CreateTask(title: "First", status: TaskItemStatus.InProgress, dueDate: Due),
            CreateTask(title: "Second", status: TaskItemStatus.Pending, dueDate: null)
        };
        _factory.TaskRepository.ListAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(tasks);
        using var client = _factory.CreateClientFor(_user);

        var response = await client.GetAsync("/api/tasks");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetArrayLength().Should().Be(2);
        body[0].GetProperty("title").GetString().Should().Be("First");
        body[0].GetProperty("status").GetString().Should().Be("InProgress");
        body[1].GetProperty("dueDate").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Get_an_existing_task_returns_200_with_the_contract_shape()
    {
        var task = CreateTask(
            title: "Write report", description: "Quarterly numbers",
            status: TaskItemStatus.Pending, dueDate: Due);
        _factory.TaskRepository.GetByIdAsync(task.Id, _user.Id, Arg.Any<CancellationToken>()).Returns(task);
        using var client = _factory.CreateClientFor(_user);

        var response = await client.GetAsync($"/api/tasks/{task.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetGuid().Should().Be(task.Id);
        body.GetProperty("title").GetString().Should().Be("Write report");
        body.GetProperty("description").GetString().Should().Be("Quarterly numbers");
        body.GetProperty("status").GetString().Should().Be("Pending");
        body.GetProperty("dueDate").GetDateTimeOffset().Should().Be(Due);
        body.GetProperty("createdAt").GetDateTimeOffset().Should().Be(Now);
        body.GetProperty("updatedAt").GetDateTimeOffset().Should().Be(Now);
    }

    [Fact]
    public async Task Get_a_missing_task_returns_404()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.GetAsync($"/api/tasks/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_returns_201_with_the_created_task_and_a_location_header()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Write report",
            description = "Quarterly numbers",
            status = "InProgress",
            dueDate = Due
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().EndWith($"/api/tasks/{id}");
        body.GetProperty("status").GetString().Should().Be("InProgress");
        body.GetProperty("dueDate").GetDateTimeOffset().Should().Be(Due);
        await _factory.TaskRepository.Received(1).AddAsync(
            Arg.Is<TaskItem>(t => t.UserId == _user.Id && t.Title == "Write report"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_with_an_invalid_status_string_returns_400_not_500()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PostAsJsonAsync(
            "/api/tasks", new { title = "x", status = "NotAStatus" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.TryGetProperty("errors", out _).Should().BeTrue(
            "binding failures use the same ValidationProblemDetails shape as Application validation");
    }

    [Fact]
    public async Task Create_with_a_missing_title_returns_400_with_the_title_key()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PostAsJsonAsync("/api/tasks", new { status = "Pending" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty("title", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Create_with_a_missing_status_returns_400_with_the_status_key()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Write report" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty("status", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Put_returns_200_with_the_updated_task()
    {
        var task = CreateTask(title: "Old title", status: TaskItemStatus.Pending, dueDate: null);
        _factory.TaskRepository.GetByIdAsync(task.Id, _user.Id, Arg.Any<CancellationToken>()).Returns(task);
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", new
        {
            title = "New title",
            description = "Updated",
            status = "Done",
            dueDate = Due
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetGuid().Should().Be(task.Id);
        body.GetProperty("title").GetString().Should().Be("New title");
        body.GetProperty("status").GetString().Should().Be("Done");
        await _factory.TaskRepository.Received(1).UpdateAsync(
            Arg.Is<TaskItem>(t => t.Id == task.Id && t.Status == TaskItemStatus.Done),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Put_a_missing_task_returns_404()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PutAsJsonAsync(
            $"/api/tasks/{Guid.NewGuid()}", new { title = "New title", status = "Done" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_with_a_blank_title_returns_400_and_never_touches_the_repository()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.PutAsJsonAsync(
            $"/api/tasks/{Guid.NewGuid()}", new { title = "   ", status = "Done" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        errors.TryGetProperty("title", out _).Should().BeTrue();
        await _factory.TaskRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task Delete_an_existing_task_returns_204_with_an_empty_body()
    {
        var id = Guid.NewGuid();
        _factory.TaskRepository.DeleteAsync(id, _user.Id, Arg.Any<CancellationToken>()).Returns(true);
        using var client = _factory.CreateClientFor(_user);

        var response = await client.DeleteAsync($"/api/tasks/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_a_missing_task_returns_404()
    {
        using var client = _factory.CreateClientFor(_user);

        var response = await client.DeleteAsync($"/api/tasks/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public static TheoryData<string, string> ProtectedTaskRoutes => new()
    {
        { "GET", "/api/tasks" },
        { "GET", $"/api/tasks/{Guid.NewGuid()}" },
        { "POST", "/api/tasks" },
        { "PUT", $"/api/tasks/{Guid.NewGuid()}" },
        { "DELETE", $"/api/tasks/{Guid.NewGuid()}" }
    };

    [Theory]
    [MemberData(nameof(ProtectedTaskRoutes))]
    public async Task Task_routes_without_a_token_return_401_with_an_empty_body(string method, string url)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Unexpected_errors_return_an_opaque_500_without_internals()
    {
        _factory.TaskRepository.ListAsync(_user.Id, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("connection string with credentials"));
        using var client = _factory.CreateClientFor(_user);

        var response = await client.GetAsync("/api/tasks");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("connection string");
        body.Should().NotContain("InvalidOperationException");
    }

    private TaskItem CreateTask(
        string title = "Task",
        string? description = null,
        TaskItemStatus status = TaskItemStatus.Pending,
        DateTimeOffset? dueDate = null)
    {
        return TaskItem.Rehydrate(Guid.NewGuid(), _user.Id, title, description, status, dueDate, Now, Now);
    }
}
