using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using Xunit;
using TaskModel = TeamTaskApp.API.Models.Task;

namespace TeamTaskApp.API.Tests;

public class TaskTemplateApplyTests : TestBase, IClassFixture<WebApplicationFactory<Program>>
{
    public TaskTemplateApplyTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_WithValidData_ShouldCreateTask()
    {
        var user = CreateTestUser("applyuser", "apply@test.com");
        var project = CreateTestProject(user, "Test Project");
        var template = CreateTestTemplate(user, "Test Template");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var applyDto = new ApplyTemplateDto
        {
            ProjectId = project.Id,
            Title = "Applied Task Title",
            Description = "Applied Task Description",
            Priority = TaskPriority.High
        };

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/{template.Id}/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var task = await _dbContext.Tasks.FirstOrDefaultAsync(t => t.Title == "Applied Task Title");
        task.Should().NotBeNull();
        task!.Description.Should().Be("Applied Task Description");
        task.Priority.Should().Be(TaskPriority.High);
        task.ProjectId.Should().Be(project.Id);
        task.CreatedById.Should().Be(user.Id);
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_WithoutOverride_ShouldUseTemplateValues()
    {
        var user = CreateTestUser("applyuser2", "apply2@test.com");
        var project = CreateTestProject(user, "Test Project 2");
        
        var template = new TaskTemplate
        {
            Title = "Template Title",
            Description = "Template Description",
            Priority = TaskPriority.Medium,
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.TaskTemplates.Add(template);
        _dbContext.SaveChanges();

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var applyDto = new ApplyTemplateDto
        {
            ProjectId = project.Id
        };

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/{template.Id}/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var task = await _dbContext.Tasks.FirstOrDefaultAsync(t => t.Title == "Template Title");
        task.Should().NotBeNull();
        task!.Description.Should().Be("Template Description");
        task.Priority.Should().Be(TaskPriority.Medium);
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_ShouldCreateLogEntry()
    {
        var user = CreateTestUser("loguser", "log@test.com");
        var project = CreateTestProject(user, "Test Project");
        var template = CreateTestTemplate(user, "Test Template");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var applyDto = new ApplyTemplateDto
        {
            ProjectId = project.Id,
            Title = "Test Task from Template"
        };

        var logCountBefore = await _dbContext.LogEntries.CountAsync();

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/{template.Id}/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var logCountAfter = await _dbContext.LogEntries.CountAsync();
        logCountAfter.Should().Be(logCountBefore + 1);

        var logEntry = await _dbContext.LogEntries
            .OrderByDescending(l => l.Id)
            .FirstOrDefaultAsync();

        logEntry.Should().NotBeNull();
        logEntry!.Action.Should().Be(LogAction.Create);
        logEntry.EntityType.Should().Be("Task");
        logEntry.UserId.Should().Be(user.Id);
        logEntry.Details.Should().Contain("Test Template");
        logEntry.Details.Should().Contain("Test Task from Template");
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_WithInvalidProject_ShouldReturnNotFound()
    {
        var user = CreateTestUser("invalidprojuser", "invalidproj@test.com");
        var template = CreateTestTemplate(user, "Test Template");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var applyDto = new ApplyTemplateDto
        {
            ProjectId = 999999,
            Title = "Test Task"
        };

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/{template.Id}/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_WithUserNotInProject_ShouldReturnForbidden()
    {
        var user1 = CreateTestUser("userinproj", "userinproj@test.com");
        var user2 = CreateTestUser("usernotinproj", "usernotinproj@test.com");
        
        var project = CreateTestProject(user1, "User1's Project");
        var template = CreateTestTemplate(user2, "User2's Template");

        var token = GetAuthToken(user2);
        SetAuthHeader(token);

        var applyDto = new ApplyTemplateDto
        {
            ProjectId = project.Id,
            Title = "Test Task"
        };

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/{template.Id}/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_WithNonexistentTemplate_ShouldReturnNotFound()
    {
        var user = CreateTestUser("notemplateuser", "notemplate@test.com");
        var project = CreateTestProject(user, "Test Project");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var applyDto = new ApplyTemplateDto
        {
            ProjectId = project.Id,
            Title = "Test Task"
        };

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/999999/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
