using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly TaskService _tasks;

    public ProjectsController(TaskService tasks)
    {
        _tasks = tasks;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<List<ProjectResponse>>> GetAll()
    {
        return Ok(await _tasks.GetProjectsAsync(CurrentUserId));
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(CreateProjectRequest req)
    {
        var created = await _tasks.CreateProjectAsync(CurrentUserId, req);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpGet("{id:int}/stats")]
    public async Task<ActionResult<ProjectStatsResponse>> GetStats(int id)
    {
        var stats = await _tasks.GetProjectStatsAsync(CurrentUserId, id);
        return stats is null ? NotFound() : Ok(stats);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await _tasks.DeleteProjectAsync(CurrentUserId, id);
        return deleted ? NoContent() : NotFound();
    }
}
