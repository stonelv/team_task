using System.Text.Json;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.Services
{
    public interface ILogService
    {
        System.Threading.Tasks.Task LogAsync(LogAction action, string entityType, int entityId, int userId, string? details = null);
        System.Threading.Tasks.Task LogWithChangesAsync(LogAction action, string entityType, int entityId, int userId, 
            Dictionary<string, object?>? oldValues = null, 
            Dictionary<string, object?>? newValues = null, 
            List<string>? changedFields = null, 
            string? details = null);
    }

    public class LogService : ILogService
    {
        private readonly AppDbContext _context;

        public LogService(AppDbContext context)
        {
            _context = context;
        }

        public async System.Threading.Tasks.Task LogAsync(LogAction action, string entityType, int entityId, int userId, string? details = null)
        {
            var logEntry = new LogEntry
            {
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                UserId = userId,
                Details = details
            };

            _context.LogEntries.Add(logEntry);
            await _context.SaveChangesAsync();
        }

        public async System.Threading.Tasks.Task LogWithChangesAsync(LogAction action, string entityType, int entityId, int userId, 
            Dictionary<string, object?>? oldValues = null, 
            Dictionary<string, object?>? newValues = null, 
            List<string>? changedFields = null, 
            string? details = null)
        {
            var logEntry = new LogEntry
            {
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                UserId = userId,
                Details = details,
                OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues) : null,
                NewValues = newValues != null ? JsonSerializer.Serialize(newValues) : null,
                ChangedFields = changedFields != null ? JsonSerializer.Serialize(changedFields) : null
            };

            _context.LogEntries.Add(logEntry);
            await _context.SaveChangesAsync();
        }
    }
}
