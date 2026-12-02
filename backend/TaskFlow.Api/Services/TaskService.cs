using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Models;
using TaskStatus = TaskFlow.Api.Models.TaskStatus;

namespace TaskFlow.Api.Services;

public class TaskService
{
    private readonly AppDbContext _db;

    public TaskService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ProjectResponse>> GetProjectsAsync(int userId)
    {
        return await _db.Projects
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectResponse(
                p.Id,
                p.Name,
                p.Description,
                p.CreatedAt,
                p.Tasks.Count
            ))
            .ToListAsync();
    }

    public async Task<ProjectResponse> CreateProjectAsync(int userId, CreateProjectRequest req)
    {
        var project = new Project
        {
            UserId = userId,
            Name = req.Name.Trim(),
            Description = req.Description?.Trim() ?? string.Empty
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();

        return new ProjectResponse(project.Id, project.Name, project.Description, project.CreatedAt, 0);
    }

    public async Task<bool> DeleteProjectAsync(int userId, int projectId)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);
        if (project is null) return false;

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<TaskResponse>?> GetTasksAsync(int userId, int projectId)
    {
        bool ownsProject = await _db.Projects.AnyAsync(p => p.Id == projectId && p.UserId == userId);
        if (!ownsProject) return null;

        return await _db.Tasks
            .Where(t => t.ProjectId == projectId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => ToResponse(t))
            .ToListAsync();
    }

    public async Task<TaskResponse?> CreateTaskAsync(int userId, int projectId, CreateTaskRequest req)
    {
        bool ownsProject = await _db.Projects.AnyAsync(p => p.Id == projectId && p.UserId == userId);
        if (!ownsProject) return null;

        var priority = Enum.TryParse<TaskPriority>(req.Priority, true, out var parsedPriority)
            ? parsedPriority
            : TaskPriority.Medium;

        var task = new TaskItem
        {
            ProjectId = projectId,
            Title = req.Title.Trim(),
            Description = req.Description?.Trim() ?? string.Empty,
            Priority = priority,
            Status = TaskStatus.Todo
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<TaskResponse?> UpdateTaskAsync(int userId, int taskId, UpdateTaskRequest req)
    {
        var task = await _db.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId && t.Project != null && t.Project.UserId == userId);

        if (task is null) return null;

        if (!string.IsNullOrWhiteSpace(req.Title))
            task.Title = req.Title.Trim();

        if (req.Description is not null)
            task.Description = req.Description.Trim();

        if (!string.IsNullOrWhiteSpace(req.Status))
        {
            if (!Enum.TryParse<TaskStatus>(req.Status, true, out var parsedStatus))
                throw new ArgumentException($"Geçersiz görev durumu: {req.Status}");
            task.Status = parsedStatus;
        }

        if (!string.IsNullOrWhiteSpace(req.Priority))
        {
            if (!Enum.TryParse<TaskPriority>(req.Priority, true, out var parsedPriority))
                throw new ArgumentException($"Geçersiz öncelik seviyesi: {req.Priority}");
            task.Priority = parsedPriority;
        }

        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<bool> DeleteTaskAsync(int userId, int taskId)
    {
        var task = await _db.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId && t.Project != null && t.Project.UserId == userId);

        if (task is null) return false;

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<ProjectStatsResponse?> GetProjectStatsAsync(int userId, int projectId)
    {
        bool ownsProject = await _db.Projects.AnyAsync(p => p.Id == projectId && p.UserId == userId);
        if (!ownsProject) return null;

        var statuses = await _db.Tasks
            .Where(t => t.ProjectId == projectId)
            .Select(t => t.Status)
            .ToListAsync();

        int total = statuses.Count;
        int todo = statuses.Count(s => s == TaskStatus.Todo);
        int inProgress = statuses.Count(s => s == TaskStatus.InProgress);
        int done = statuses.Count(s => s == TaskStatus.Done);
        double rate = total == 0 ? 0.0 : Math.Round((done / (double)total) * 100.0, 1);

        return new ProjectStatsResponse(projectId, total, todo, inProgress, done, rate);
    }

    private static TaskResponse ToResponse(TaskItem t) => new(
        t.Id,
        t.ProjectId,
        t.Title,
        t.Description,
        t.Status.ToString(),
        t.Priority.ToString(),
        t.CreatedAt,
        t.UpdatedAt
    );
}
