using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public class TaskTemplateSubTask
    {
        [Key]
        public int Id { get; set; }

        public int TaskTemplateId { get; set; }
        public TaskTemplate TaskTemplate { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        public int Order { get; set; } = 0;
    }
}
