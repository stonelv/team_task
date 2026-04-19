using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace TeamTaskApp.API.Models
{
    public enum LogAction
    {
        Create,
        Update,
        Delete,
        Assign,
        Unassign,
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

        [MaxLength(1000)]
        public string? Details { get; set; }

        public string? OldValues { get; set; }

        public string? NewValues { get; set; }

        public string? ChangedFields { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public Dictionary<string, object?>? GetOldValues()
        {
            if (string.IsNullOrEmpty(OldValues)) return null;
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, object?>>(OldValues);
            }
            catch
            {
                return null;
            }
        }

        public Dictionary<string, object?>? GetNewValues()
        {
            if (string.IsNullOrEmpty(NewValues)) return null;
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, object?>>(NewValues);
            }
            catch
            {
                return null;
            }
        }

        public List<string>? GetChangedFields()
        {
            if (string.IsNullOrEmpty(ChangedFields)) return null;
            try
            {
                return JsonSerializer.Deserialize<List<string>>(ChangedFields);
            }
            catch
            {
                return null;
            }
        }
    }
}
