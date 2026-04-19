using System.ComponentModel.DataAnnotations;
using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.DTOs
{
    public class CreateTaskTemplateDto
    {
        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        public List<string> Tags { get; set; } = new List<string>();

        public List<CreateSubTaskDto> SubTasks { get; set; } = new List<CreateSubTaskDto>();
    }

    public class UpdateTaskTemplateDto
    {
        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public TaskPriority Priority { get; set; }

        public List<string> Tags { get; set; } = new List<string>();

        public List<CreateSubTaskDto> SubTasks { get; set; } = new List<CreateSubTaskDto>();
    }

    public class CreateSubTaskDto
    {
        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        public int Order { get; set; } = 0;
    }

    public class TaskTemplateResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TaskPriority Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public UserResponseDto CreatedBy { get; set; } = new UserResponseDto();
        public List<string> Tags { get; set; } = new List<string>();
        public List<SubTaskResponseDto> SubTasks { get; set; } = new List<SubTaskResponseDto>();
    }

    public class SubTaskResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Order { get; set; }
    }

    public class ApplyTemplateDto
    {
        public int ProjectId { get; set; }
        
        [MaxLength(100)]
        public string? Title { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        public TaskPriority? Priority { get; set; }

        public int? AssignedToId { get; set; }

        public DateTime? DueDate { get; set; }
    }
}
