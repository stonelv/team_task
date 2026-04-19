using System.ComponentModel.DataAnnotations;
using TaskModel = TeamTaskApp.API.Models.Task;

namespace TeamTaskApp.API.Models
{
    public enum NotificationType
    {
        TaskDueIn24Hours,
        TaskDueIn1Hour
    }

    public class Notification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public NotificationType Type { get; set; }

        [Required]
        [MaxLength(200)]
        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int TaskId { get; set; }
        public TaskModel Task { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
