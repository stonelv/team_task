using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.DTOs
{
    public class PaginatedResponse<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;
    }

    public class LogEntryResponseDto
    {
        public int Id { get; set; }
        public LogAction Action { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public string? Details { get; set; }
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        public string? ChangedFields { get; set; }
        public DateTime CreatedAt { get; set; }
        public UserResponseDto User { get; set; } = new UserResponseDto();
    }
}
