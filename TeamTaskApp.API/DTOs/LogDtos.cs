using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.DTOs
{
    public class LogEntryResponseDto
    {
        public int Id { get; set; }
        public LogAction Action { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public string? Details { get; set; }
        public DateTime CreatedAt { get; set; }
        public UserResponseDto User { get; set; } = new UserResponseDto();
    }
}
