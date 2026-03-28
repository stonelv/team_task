using TeamTask.Api.Data;
using TeamTask.Api.Models;

namespace TeamTask.Api.Services
{
    public interface IOperationLogService
    {
        Task LogOperationAsync(OperationType type, string description, string? entityType = null, int? entityId = null, int? userId = null);
    }

    public class OperationLogService : IOperationLogService
    {
        private readonly TeamTaskDbContext _context;

        public OperationLogService(TeamTaskDbContext context)
        {
            _context = context;
        }

        public async Task LogOperationAsync(OperationType type, string description, string? entityType = null, int? entityId = null, int? userId = null)
        {
            var log = new OperationLog
            {
                OperationType = type,
                Description = description,
                EntityType = entityType,
                EntityId = entityId,
                UserId = userId ?? 0
            };

            _context.OperationLogs.Add(log);
            await _context.SaveChangesAsync();
        }
    }
}
