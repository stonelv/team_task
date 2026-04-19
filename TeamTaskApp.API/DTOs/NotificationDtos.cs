using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.DTOs
{
    public class NotificationResponseDto
    {
        public int Id { get; set; }
        public NotificationType Type { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public int TaskId { get; set; }
        public string TaskTitle { get; set; } = string.Empty;
        public int UserId { get; set; }
    }

    public class UnreadNotificationsCountDto
    {
        public int Count { get; set; }
    }
}
