using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public enum LogAction
    {
        Create,
        Update,
        Delete,
        Assign,
        Comment,
        StatusChange
    }

    public class LogEntry
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public LogAction Action { get; set; }

        [Required]
        [MaxLength(50)]
        public string EntityType { get; set; } = string.Empty;

        public int EntityId { get; set; }

        [MaxLength(500)]
        public string? Details { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
