using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.DTOs
{
    // 请求 DTOs
    public class CreateTimeEntryRequest
    {
        [Required]
        public int ProjectId { get; set; }
        
        public int? TaskId { get; set; }
        
        [Required]
        public DateTime StartTime { get; set; }
        
        public DateTime? EndTime { get; set; }
        
        public int? DurationMinutes { get; set; }
        
        [MaxLength(500)]
        public string? Description { get; set; }
    }

    public class UpdateTimeEntryRequest
    {
        public int? TaskId { get; set; }
        
        public DateTime? StartTime { get; set; }
        
        public DateTime? EndTime { get; set; }
        
        public int? DurationMinutes { get; set; }
        
        [MaxLength(500)]
        public string? Description { get; set; }
    }

    public class StartTimerRequest
    {
        [Required]
        public int ProjectId { get; set; }
        
        public int? TaskId { get; set; }
        
        [MaxLength(500)]
        public string? Description { get; set; }
    }

    public class EndTimerRequest
    {
        [MaxLength(500)]
        public string? Description { get; set; }
    }

    // 查询参数
    public class TimeEntryQueryParameters
    {
        public int? ProjectId { get; set; }
        public int? UserId { get; set; }
        public int? TaskId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    // 响应 DTOs
    public class TimeEntryResponse
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int? TaskId { get; set; }
        public string? TaskTitle { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int? DurationMinutes { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class DailySummaryResponse
    {
        public DateTime Date { get; set; }
        public int TotalMinutes { get; set; }
        public int EntryCount { get; set; }
    }

    public class MemberSummaryResponse
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int TotalMinutes { get; set; }
        public int EntryCount { get; set; }
    }

    public class PaginatedResponse<T>
    {
        public IEnumerable<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
