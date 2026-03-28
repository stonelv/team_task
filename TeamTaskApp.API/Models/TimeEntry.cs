using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public class TimeEntry
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public int? TaskId { get; set; }
        public Task? Task { get; set; }

        [Required]
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        
        // 时长（分钟），当EndTime不为null时自动计算
        public int? DurationMinutes { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}