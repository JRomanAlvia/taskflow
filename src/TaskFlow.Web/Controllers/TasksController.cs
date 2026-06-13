using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application;
using TaskFlow.Web.Contracts;

namespace TaskFlow.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
[Tags("Tasks")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class TasksController : ControllerBase
{
    private readonly TaskService _taskService;

    public TasksController(TaskService taskService)
    {
        _taskService = taskService;
    }

    /// <summary>Lists the current user's tasks.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<TaskResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TaskResponse>>> List(CancellationToken cancellationToken)
    {
        var tasks = await _taskService.ListAsync(User.GetUserId(), cancellationToken);
        return tasks.Select(TaskResponse.From).ToList();
    }

    /// <summary>Gets one task by id. 404 if missing or not owned by the caller.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetByIdAsync(id, User.GetUserId(), cancellationToken);
        return TaskResponse.From(task);
    }

    /// <summary>Creates a task. Returns 201 with a Location header to the new task.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponse>> Create(
        TaskWriteRequest request, CancellationToken cancellationToken)
    {
        var task = await _taskService.CreateAsync(User.GetUserId(), request.ToCommand(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, TaskResponse.From(task));
    }

    /// <summary>Replaces a task. 404 if missing or not owned by the caller.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> Update(
        Guid id, TaskWriteRequest request, CancellationToken cancellationToken)
    {
        var task = await _taskService.UpdateAsync(id, User.GetUserId(), request.ToCommand(), cancellationToken);
        return TaskResponse.From(task);
    }

    /// <summary>Deletes a task. 404 if missing or not owned by the caller.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _taskService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
