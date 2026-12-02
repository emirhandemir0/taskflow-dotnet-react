using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.DTOs;

public record RegisterRequest(
    [Required, MinLength(2), MaxLength(100)] string FullName,
    [Required, EmailAddress, MaxLength(150)] string Email,
    [Required, MinLength(6), MaxLength(100)] string Password
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponse(string Token, int UserId, string FullName, string Email);

public record CreateProjectRequest(
    [Required, MinLength(2), MaxLength(120)] string Name,
    [MaxLength(500)] string? Description
);

public record ProjectResponse(
    int Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    int TaskCount
);

public record ProjectStatsResponse(
    int ProjectId,
    int TotalTasks,
    int TodoCount,
    int InProgressCount,
    int DoneCount,
    double CompletionRate
);

public record CreateTaskRequest(
    [Required, MinLength(2), MaxLength(160)] string Title,
    [MaxLength(1000)] string? Description,
    string? Priority
);

public record UpdateTaskRequest(
    [MinLength(2), MaxLength(160)] string? Title,
    [MaxLength(1000)] string? Description,
    string? Status,
    string? Priority
);

public record TaskResponse(
    int Id,
    int ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
