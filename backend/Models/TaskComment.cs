using System;

namespace TeamTask.Api.Models
{
    public class TaskComment
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public int TaskId { get; set; }
        public TaskItem? Task { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
    }
}
