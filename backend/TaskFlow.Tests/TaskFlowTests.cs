using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TaskFlow.Api.Data;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Models;
using TaskFlow.Api.Services;

namespace TaskFlow.Tests;

public class TaskFlowTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly TaskService _service;

    public TaskFlowTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _service = new TaskService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly()
    {
        string hash = PasswordHasher.Hash("Sifre123!");
        Assert.NotEqual("Sifre123!", hash);
        Assert.True(PasswordHasher.Verify("Sifre123!", hash));
        Assert.False(PasswordHasher.Verify("YanlisSifre", hash));
    }

    [Fact]
    public void JwtTokenService_GeneratesReadableClaims()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestSecretKeyForUnitTestsOnly_2026!!",
                ["Jwt:Issuer"] = "TaskFlow.Api",
                ["Jwt:Audience"] = "TaskFlow.Client"
            })
            .Build();

        var jwt = new JwtTokenService(config);
        var user = new User { Id = 42, FullName = "Emirhan Demir", Email = "emirhan@test.local" };
        string tokenString = jwt.CreateToken(user);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
        Assert.Equal("42", parsed.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("emirhan@test.local", parsed.Claims.First(c => c.Type == ClaimTypes.Email).Value);
    }

    [Fact]
    public async Task TaskService_CrudAndOwnershipChecksWork()
    {
        var owner = new User { FullName = "Owner", Email = "owner@test.local", PasswordHash = "x" };
        var other = new User { FullName = "Other", Email = "other@test.local", PasswordHash = "x" };
        _db.Users.AddRange(owner, other);
        await _db.SaveChangesAsync();

        var project = await _service.CreateProjectAsync(owner.Id, new CreateProjectRequest("Backend API", "Test"));
        var task = await _service.CreateTaskAsync(owner.Id, project.Id, new CreateTaskRequest("JWT ekle", "Bearer", "High"));

        Assert.NotNull(task);
        Assert.Equal("Todo", task.Status);
        Assert.Equal("High", task.Priority);

        var updated = await _service.UpdateTaskAsync(owner.Id, task.Id, new UpdateTaskRequest(null, null, "InProgress", null));
        Assert.NotNull(updated);
        Assert.Equal("InProgress", updated.Status);

        // Cross-user access must be denied
        Assert.Null(await _service.GetTasksAsync(other.Id, project.Id));
        Assert.Null(await _service.UpdateTaskAsync(other.Id, task.Id, new UpdateTaskRequest(null, null, "Done", null)));
        Assert.False(await _service.DeleteTaskAsync(other.Id, task.Id));
        Assert.False(await _service.DeleteProjectAsync(other.Id, project.Id));

        // Owner delete succeeds
        Assert.True(await _service.DeleteTaskAsync(owner.Id, task.Id));
        Assert.True(await _service.DeleteProjectAsync(owner.Id, project.Id));
    }

    [Fact]
    public async Task TaskService_ComputesProjectStatsCorrectly()
    {
        var user = new User { FullName = "Stats User", Email = "stats@test.local", PasswordHash = "x" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var project = await _service.CreateProjectAsync(user.Id, new CreateProjectRequest("Stats Project", "Metrics"));
        var t1 = await _service.CreateTaskAsync(user.Id, project.Id, new CreateTaskRequest("T1", "", "Low"));
        var t2 = await _service.CreateTaskAsync(user.Id, project.Id, new CreateTaskRequest("T2", "", "High"));
        await _service.UpdateTaskAsync(user.Id, t1!.Id, new UpdateTaskRequest(null, null, "Done", null));

        var stats = await _service.GetProjectStatsAsync(user.Id, project.Id);
        Assert.NotNull(stats);
        Assert.Equal(2, stats.TotalTasks);
        Assert.Equal(1, stats.TodoCount);
        Assert.Equal(1, stats.DoneCount);
        Assert.Equal(50.0, stats.CompletionRate);
    }
}
