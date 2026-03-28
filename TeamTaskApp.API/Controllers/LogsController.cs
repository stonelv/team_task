using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LogsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public LogsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<LogEntryResponseDto>>> GetLogs(
            string? entityType = null,
            int? entityId = null,
            int? userId = null,
            int page = 1,
            int pageSize = 50)
        {
            var currentUserId = GetCurrentUserId();

            var query = _context.LogEntries
                .AsQueryable();

            if (!string.IsNullOrEmpty(entityType))
            {
                query = query.Where(l => l.EntityType == entityType);
            }

            if (entityId.HasValue)
            {
                query = query.Where(l => l.EntityId == entityId.Value);
            }

            if (userId.HasValue)
            {
                query = query.Where(l => l.UserId == userId.Value);
            }

            var logs = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new LogEntryResponseDto
                {
                    Id = l.Id,
                    Action = l.Action,
                    EntityType = l.EntityType,
                    EntityId = l.EntityId,
                    Details = l.Details,
                    CreatedAt = l.CreatedAt,
                    User = new UserResponseDto
                    {
                        Id = l.User.Id,
                        Username = l.User.Username,
                        Email = l.User.Email,
                        CreatedAt = l.User.CreatedAt
                    }
                })
                .ToListAsync();

            return Ok(logs);
        }
    }
}
