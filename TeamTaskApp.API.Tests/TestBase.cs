using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;
using TeamTaskApp.API.Services;
using Xunit;
using TaskModel = TeamTaskApp.API.Models.Task;

namespace TeamTaskApp.API.Tests;

public class TestBase : IClassFixture<WebApplicationFactory<Program>>
{
    protected readonly WebApplicationFactory<Program> _factory;
    protected readonly HttpClient _client;
    protected readonly IServiceScope _scope;
    protected readonly AppDbContext _dbContext;
    protected readonly IJwtService _jwtService;

    public TestBase(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid().ToString());
                });

                var sp = services.BuildServiceProvider();
                using (var scope = sp.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    db.Database.EnsureCreated();
                }
            });
        });

        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _jwtService = _scope.ServiceProvider.GetRequiredService<IJwtService>();
    }

    protected User CreateTestUser(string username = "testuser", string email = "test@example.com")
    {
        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Test123!")
        };
        _dbContext.Users.Add(user);
        _dbContext.SaveChanges();
        return user;
    }

    protected Project CreateTestProject(User owner, string name = "Test Project")
    {
        var project = new Project
        {
            Name = name,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Projects.Add(project);
        _dbContext.SaveChanges();

        var member = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = owner.Id,
            Role = ProjectRole.Owner,
            JoinedAt = DateTime.UtcNow
        };
        _dbContext.ProjectMembers.Add(member);
        _dbContext.SaveChanges();

        return project;
    }

    protected TaskTemplate CreateTestTemplate(User creator, string title = "Test Template")
    {
        var template = new TaskTemplate
        {
            Title = title,
            Description = "Test description",
            Priority = TaskPriority.Medium,
            CreatedById = creator.Id,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.TaskTemplates.Add(template);
        _dbContext.SaveChanges();

        var tag = new TaskTemplateTag
        {
            TaskTemplateId = template.Id,
            Name = "TestTag"
        };
        _dbContext.TaskTemplateTags.Add(tag);

        var subTask = new TaskTemplateSubTask
        {
            TaskTemplateId = template.Id,
            Title = "SubTask 1",
            Order = 1
        };
        _dbContext.TaskTemplateSubTasks.Add(subTask);
        _dbContext.SaveChanges();

        return template;
    }

    protected string GetAuthToken(User user)
    {
        return _jwtService.GenerateToken(user);
    }

    protected void SetAuthHeader(string token)
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected void ClearAuthHeader()
    {
        _client.DefaultRequestHeaders.Authorization = null;
    }
}
