using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using Xunit;

namespace TeamTaskApp.API.Tests;

public class TaskTemplateCrudTests : TestBase, IClassFixture<WebApplicationFactory<Program>>
{
    public TaskTemplateCrudTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTemplate_WithValidData_ShouldReturnCreated()
    {
        var user = CreateTestUser("cruduser1", "crud1@test.com");
        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var createDto = new CreateTaskTemplateDto
        {
            Title = "New Test Template",
            Description = "This is a test template",
            Priority = TaskPriority.High,
            Tags = new List<string> { "Tag1", "Tag2" },
            SubTasks = new List<CreateSubTaskDto>
            {
                new() { Title = "SubTask A", Order = 1 },
                new() { Title = "SubTask B", Order = 2 }
            }
        };

        var response = await _client.PostAsJsonAsync("/api/tasktemplates", createDto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var responseDto = await response.Content.ReadFromJsonAsync<TaskTemplateResponseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Title.Should().Be(createDto.Title);
        responseDto.Priority.Should().Be(createDto.Priority);
        responseDto.Tags.Should().Contain("Tag1");
        responseDto.Tags.Should().Contain("Tag2");
        responseDto.SubTasks.Should().HaveCount(2);
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTemplates_ShouldReturnUserTemplates()
    {
        var user1 = CreateTestUser("user1", "user1@test.com");
        var user2 = CreateTestUser("user2", "user2@test.com");

        CreateTestTemplate(user1, "User1 Template 1");
        CreateTestTemplate(user1, "User1 Template 2");
        CreateTestTemplate(user2, "User2 Template");

        var token = GetAuthToken(user1);
        SetAuthHeader(token);

        var response = await _client.GetAsync("/api/tasktemplates");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var templates = await response.Content.ReadFromJsonAsync<List<TaskTemplateResponseDto>>();
        templates.Should().NotBeNull();
        templates.Should().HaveCount(2);
        templates.Should().OnlyContain(t => t.Title.StartsWith("User1"));
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTemplates_WithSearch_ShouldFilterResults()
    {
        var user = CreateTestUser("searchuser", "search@test.com");
        CreateTestTemplate(user, "Weekly Report");
        CreateTestTemplate(user, "Monthly Summary");
        CreateTestTemplate(user, "Daily Check");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var response = await _client.GetAsync("/api/tasktemplates?search=Weekly");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var templates = await response.Content.ReadFromJsonAsync<List<TaskTemplateResponseDto>>();
        templates.Should().NotBeNull();
        templates.Should().HaveCount(1);
        templates![0].Title.Should().Be("Weekly Report");
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTemplateById_WithValidId_ShouldReturnTemplate()
    {
        var user = CreateTestUser("getuser", "get@test.com");
        var template = CreateTestTemplate(user, "Test Template");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var response = await _client.GetAsync($"/api/tasktemplates/{template.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var responseDto = await response.Content.ReadFromJsonAsync<TaskTemplateResponseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.Id.Should().Be(template.Id);
        responseDto.Title.Should().Be(template.Title);
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTemplateById_WithOtherUsersTemplate_ShouldReturnNotFound()
    {
        var user1 = CreateTestUser("owneruser", "owner@test.com");
        var user2 = CreateTestUser("otheruser", "other@test.com");
        var template = CreateTestTemplate(user1, "Owned Template");

        var token = GetAuthToken(user2);
        SetAuthHeader(token);

        var response = await _client.GetAsync($"/api/tasktemplates/{template.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTemplate_WithValidData_ShouldReturnNoContent()
    {
        var user = CreateTestUser("updateuser", "update@test.com");
        var template = CreateTestTemplate(user, "Original Title");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var updateDto = new UpdateTaskTemplateDto
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Priority = TaskPriority.Low,
            Tags = new List<string> { "UpdatedTag" },
            SubTasks = new List<CreateSubTaskDto>
            {
                new() { Title = "Updated SubTask", Order = 1 }
            }
        };

        var response = await _client.PutAsJsonAsync($"/api/tasktemplates/{template.Id}", updateDto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updatedTemplate = await _dbContext.TaskTemplates.FirstOrDefaultAsync(t => t.Id == template.Id);
        updatedTemplate.Should().NotBeNull();
        updatedTemplate!.Title.Should().Be(updateDto.Title);
        updatedTemplate.Priority.Should().Be(updateDto.Priority);
    }

    [Fact]
    public async System.Threading.Tasks.Task DeleteTemplate_WithValidId_ShouldReturnNoContent()
    {
        var user = CreateTestUser("deleteuser", "delete@test.com");
        var template = CreateTestTemplate(user, "To Delete");

        var token = GetAuthToken(user);
        SetAuthHeader(token);

        var response = await _client.DeleteAsync($"/api/tasktemplates/{template.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deletedTemplate = await _dbContext.TaskTemplates.FirstOrDefaultAsync(t => t.Id == template.Id);
        deletedTemplate.Should().BeNull();
    }
}
