using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.Services
{
    public interface ILogService
    {
        System.Threading.Tasks.Task LogAsync(LogAction action, string entityType, int entityId, int userId, string? details = null);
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
    }
}
