using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.Models;

namespace TeamTask.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OperationLogsController : ControllerBase
    {
        private readonly TeamTaskDbContext _context;

        public OperationLogsController(TeamTaskDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        }

        [HttpGet]
        public async Task<ActionResult> GetLogs([FromQuery] int? entityId, [FromQuery] string? entityType, [FromQuery] int? userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var currentUserId = GetCurrentUserId();
            var query = _context.OperationLogs
                .Include(l => l.User)
                .AsQueryable();

            if (entityId.HasValue)
            {
                query = query.Where(l => l.EntityId == entityId.Value);
            }

            if (!string.IsNullOrEmpty(entityType))
            {
                query = query.Where(l => l.EntityType == entityType);
            }

            if (userId.HasValue)
            {
                query = query.Where(l => l.UserId == userId.Value);
            }

            var totalCount = await query.CountAsync();
            var logs = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new
                {
                    l.Id,
                    l.OperationType,
                    l.Description,
                    l.EntityType,
                    l.EntityId,
                    l.UserId,
                    User = l.User != null ? new { l.User.Id, l.User.Username } : null,
                    l.CreatedAt
                })
                .ToListAsync();

            return Ok(new
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                Logs = logs
            });
        }
    }
}
