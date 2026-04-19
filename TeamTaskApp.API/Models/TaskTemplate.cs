using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public class TaskTemplate
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        public int CreatedById { get; set; }
        public User CreatedBy { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<TaskTemplateTag> Tags { get; set; } = new List<TaskTemplateTag>();
        public ICollection<TaskTemplateSubTask> SubTasks { get; set; } = new List<TaskTemplateSubTask>();
    }
}
