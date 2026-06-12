using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application;
using TaskFlow.Web.Contracts;

namespace TaskFlow.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController : ControllerBase
{
    private readonly TaskService _taskService;

    public TasksController(TaskService taskService)
    {
        _taskService = taskService;
    }

    [HttpGet]
    public async Task<ActionResult<List<TaskResponse>>> List(CancellationToken cancellationToken)
    {
        var tasks = await _taskService.ListAsync(User.GetUserId(), cancellationToken);
        return tasks.Select(TaskResponse.From).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetByIdAsync(id, User.GetUserId(), cancellationToken);
        return TaskResponse.From(task);
    }

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(
        TaskWriteRequest request, CancellationToken cancellationToken)
    {
        var task = await _taskService.CreateAsync(User.GetUserId(), request.ToCommand(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, TaskResponse.From(task));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Update(
        Guid id, TaskWriteRequest request, CancellationToken cancellationToken)
    {
        var task = await _taskService.UpdateAsync(id, User.GetUserId(), request.ToCommand(), cancellationToken);
        return TaskResponse.From(task);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _taskService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
