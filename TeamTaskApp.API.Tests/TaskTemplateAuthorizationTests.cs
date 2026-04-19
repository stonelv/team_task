using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace TeamTaskApp.API.Tests;

public class TaskTemplateAuthorizationTests : TestBase, IClassFixture<WebApplicationFactory<Program>>
{
    public TaskTemplateAuthorizationTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTemplates_WithoutAuth_ShouldReturnUnauthorized()
    {
        ClearAuthHeader();

        var response = await _client.GetAsync("/api/tasktemplates");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTemplate_WithoutAuth_ShouldReturnUnauthorized()
    {
        ClearAuthHeader();

        var createDto = new
        {
            Title = "Test Template",
            Description = "Test",
            Priority = "Medium",
            Tags = new List<string>(),
            SubTasks = new List<object>()
        };

        var response = await _client.PostAsJsonAsync("/api/tasktemplates", createDto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTemplate_WithoutAuth_ShouldReturnUnauthorized()
    {
        ClearAuthHeader();

        var updateDto = new
        {
            Title = "Updated Template",
            Description = "Test",
            Priority = "Low",
            Tags = new List<string>(),
            SubTasks = new List<object>()
        };

        var response = await _client.PutAsJsonAsync("/api/tasktemplates/1", updateDto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async System.Threading.Tasks.Task DeleteTemplate_WithoutAuth_ShouldReturnUnauthorized()
    {
        ClearAuthHeader();

        var response = await _client.DeleteAsync("/api/tasktemplates/1");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTemplate_WithOtherUsersTemplate_ShouldReturnNotFound()
    {
        var ownerUser = CreateTestUser("owner", "owner@auth.com");
        var otherUser = CreateTestUser("other", "other@auth.com");
        
        var template = CreateTestTemplate(ownerUser, "Owner's Template");

        var token = GetAuthToken(otherUser);
        SetAuthHeader(token);

        var response = await _client.GetAsync($"/api/tasktemplates/{template.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTemplate_WithOtherUsersTemplate_ShouldReturnNotFound()
    {
        var ownerUser = CreateTestUser("owner2", "owner2@auth.com");
        var otherUser = CreateTestUser("other2", "other2@auth.com");
        
        var template = CreateTestTemplate(ownerUser, "Owner's Template");

        var token = GetAuthToken(otherUser);
        SetAuthHeader(token);

        var updateDto = new
        {
            Title = "Hacked Title",
            Description = "Test",
            Priority = "Low",
            Tags = new List<string>(),
            SubTasks = new List<object>()
        };

        var response = await _client.PutAsJsonAsync($"/api/tasktemplates/{template.Id}", updateDto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task DeleteTemplate_WithOtherUsersTemplate_ShouldReturnNotFound()
    {
        var ownerUser = CreateTestUser("owner3", "owner3@auth.com");
        var otherUser = CreateTestUser("other3", "other3@auth.com");
        
        var template = CreateTestTemplate(ownerUser, "Owner's Template");

        var token = GetAuthToken(otherUser);
        SetAuthHeader(token);

        var response = await _client.DeleteAsync($"/api/tasktemplates/{template.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task ApplyTemplate_WithOtherUsersTemplate_ShouldReturnNotFound()
    {
        var ownerUser = CreateTestUser("owner4", "owner4@auth.com");
        var otherUser = CreateTestUser("other4", "other4@auth.com");
        
        var template = CreateTestTemplate(ownerUser, "Owner's Template");

        var token = GetAuthToken(otherUser);
        SetAuthHeader(token);

        var applyDto = new
        {
            ProjectId = 1,
            Title = "Test Task"
        };

        var response = await _client.PostAsJsonAsync($"/api/tasktemplates/{template.Id}/apply", applyDto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
