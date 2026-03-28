using System.ComponentModel.DataAnnotations;
using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.DTOs
{
    public class StartTimeEntryDto
    {
        [Required]
        public int ProjectId { get; set; }

        public int? TaskId { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    public class CreateTimeEntryDto
    {
        [Required]
        public int ProjectId { get; set; }

        public int? TaskId { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    public class UpdateTimeEntryDto
    {
        [Required]
        public int ProjectId { get; set; }

        public int? TaskId { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    public class TimeEntryResponseDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int? TaskId { get; set; }
        public string? TaskTitle { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public TimeSpan? Duration { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class TimeEntrySummaryDto
    {
        public DateTime Date { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public TimeSpan TotalHours { get; set; }
        public int EntryCount { get; set; }
    }

    public class ProjectTimeSummaryDto
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public TimeSpan TotalHours { get; set; }
        public int EntryCount { get; set; }
        public List<TimeEntrySummaryDto> ByUser { get; set; } = new List<TimeEntrySummaryDto>();
        public List<TimeEntrySummaryDto> ByDate { get; set; } = new List<TimeEntrySummaryDto>();
    }
}
