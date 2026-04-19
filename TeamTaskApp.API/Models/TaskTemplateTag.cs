using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public class TaskTemplateTag
    {
        [Key]
        public int Id { get; set; }

        public int TaskTemplateId { get; set; }
        public TaskTemplate TaskTemplate { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;
    }
}
