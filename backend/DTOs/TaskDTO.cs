using System;
using System.Collections.Generic;

namespace TeamTask.Api.DTOs
{
    public class SimpleUserResponse
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class CreateTaskRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Priority { get; set; }
        public DateTime? DueDate { get; set; }
        public int ProjectId { get; set; }
        public int? AssigneeId { get; set; }
    }

    public class UpdateTaskRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = "Todo";
        public string? Priority { get; set; }
        public DateTime? DueDate { get; set; }
        public int? AssigneeId { get; set; }
    }

    public class TaskCommentRequest
    {
        public string Content { get; set; } = string.Empty;
    }

    public class TaskResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public SimpleUserResponse? Assignee { get; set; }
        public SimpleUserResponse? Creator { get; set; }
        public List<TaskCommentResponse> Comments { get; set; } = new List<TaskCommentResponse>();
    }

    public class TaskCommentResponse
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public SimpleUserResponse? User { get; set; }
    }

}

