using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public class Comment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int TaskId { get; set; }
        public Task Task { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
