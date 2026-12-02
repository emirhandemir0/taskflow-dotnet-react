using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly TaskService _tasks;

    public TasksController(TaskService tasks)
    {
        _tasks = tasks;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/projects/{projectId:int}/tasks")]
    public async Task<ActionResult<List<TaskResponse>>> GetByProject(int projectId)
    {
        var items = await _tasks.GetTasksAsync(CurrentUserId, projectId);
        return items is null ? NotFound() : Ok(items);
    }

    [HttpPost("api/projects/{projectId:int}/tasks")]
    public async Task<ActionResult<TaskResponse>> Create(int projectId, CreateTaskRequest req)
    {
        var created = await _tasks.CreateTaskAsync(CurrentUserId, projectId, req);
        return created is null ? NotFound() : Created("", created);
    }

    [HttpPatch("api/tasks/{id:int}")]
    public async Task<ActionResult<TaskResponse>> Update(int id, UpdateTaskRequest req)
    {
        try
        {
            var updated = await _tasks.UpdateTaskAsync(CurrentUserId, id, req);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("api/tasks/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await _tasks.DeleteTaskAsync(CurrentUserId, id);
        return deleted ? NoContent() : NotFound();
    }
}
