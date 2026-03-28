using System;
using System.Collections.Generic;

namespace TeamTask.Api.Models
{
    public enum TaskStatus
    {
        Todo,
        InProgress,
        Completed
    }

    public enum TaskPriority
    {
        Low,
        Medium,
        High
    }

    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TaskStatus Status { get; set; } = TaskStatus.Todo;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public DateTime? DueDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        
        public int ProjectId { get; set; }
        public Project? Project { get; set; }
        public int? AssigneeId { get; set; }
        public User? Assignee { get; set; }
        public int CreatorId { get; set; }
        public User? Creator { get; set; }
        
        public ICollection<TaskComment> Comments { get; set; } = new List<TaskComment>();
    }
}
