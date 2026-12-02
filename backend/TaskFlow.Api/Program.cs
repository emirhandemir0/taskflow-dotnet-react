using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Api.Data;
using TaskFlow.Api.Models;
using TaskFlow.Api.Services;
using TaskStatus = TaskFlow.Api.Models.TaskStatus;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=taskflow.db";
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? "TaskFlow_LocalDev_Secret_Key_ChangeInProd_2026!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "TaskFlow.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "TaskFlow.Client";

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connectionString));
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<TaskService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("FrontendDev", policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.Users.Any())
    {
        var demoUser = new User
        {
            FullName = "Demo Geliştirici",
            Email = "demo@taskflow.local",
            PasswordHash = PasswordHasher.Hash("Demo1234!")
        };
        var demoProject = new Project
        {
            Name = "Staj Hazırlık Panosu",
            Description = "Örnek Kanban proje akışı",
            User = demoUser,
            Tasks = new List<TaskItem>
            {
                new() { Title = "API endpointlerini incele", Description = "/openapi/v1.json üzerinden OpenAPI şemasına bak", Status = TaskStatus.Done, Priority = TaskPriority.Medium },
                new() { Title = "Kanban sürükle / taşı akışını test et", Description = "Görev durumunu Devam Ediyor aşamasına geçir", Status = TaskStatus.InProgress, Priority = TaskPriority.High },
                new() { Title = "Yeni görev oluştur", Description = "Üst formdan düşük veya yüksek öncelikli görev ekle", Status = TaskStatus.Todo, Priority = TaskPriority.Low }
            }
        };
        db.Users.Add(demoUser);
        db.Projects.Add(demoProject);
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("FrontendDev");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", service = "TaskFlow.Api" }));
app.MapControllers();

app.Run();
