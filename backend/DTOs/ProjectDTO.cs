using System;
using System.Collections.Generic;

namespace TeamTask.Api.DTOs
{
    public class CreateProjectRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class UpdateProjectRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class InviteMemberRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = "Member";
    }

    public class ProjectResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<ProjectMemberResponse> Members { get; set; } = new List<ProjectMemberResponse>();
    }

    public class ProjectMemberResponse
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}
