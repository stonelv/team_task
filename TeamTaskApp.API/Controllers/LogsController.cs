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

        private async Task<bool> CanUserAccessTask(int taskId, int userId)
        {
            return await _context.Tasks
                .AnyAsync(t => t.Id == taskId && t.Project.Members.Any(m => m.UserId == userId));
        }

        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<LogEntryResponseDto>>> GetLogs(
            string? entityType = null,
            int? entityId = null,
            int? userId = null,
            int page = 1,
            int pageSize = 20)
        {
            var currentUserId = GetCurrentUserId();

            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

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

            if (!string.IsNullOrEmpty(entityType) && entityType == "Task" && entityId.HasValue)
            {
                var canAccess = await CanUserAccessTask(entityId.Value, currentUserId);
                if (!canAccess)
                {
                    return Forbid();
                }
            }
            else
            {
                var accessibleTaskIds = await _context.Tasks
                    .Where(t => t.Project.Members.Any(m => m.UserId == currentUserId))
                    .Select(t => t.Id)
                    .ToListAsync();

                query = query.Where(l => l.EntityType == "Task" && accessibleTaskIds.Contains(l.EntityId));
            }

            var totalCount = await query.CountAsync();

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
                    OldValues = l.OldValues,
                    NewValues = l.NewValues,
                    ChangedFields = l.ChangedFields,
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

            var response = new PaginatedResponse<LogEntryResponseDto>
            {
                Items = logs,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };

            return Ok(response);
        }

        [HttpGet("task/{taskId}")]
        public async Task<ActionResult<PaginatedResponse<LogEntryResponseDto>>> GetTaskLogs(
            int taskId,
            int page = 1,
            int pageSize = 20)
        {
            var currentUserId = GetCurrentUserId();

            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var canAccess = await CanUserAccessTask(taskId, currentUserId);
            if (!canAccess)
            {
                var taskExists = await _context.Tasks.AnyAsync(t => t.Id == taskId);
                return taskExists ? Forbid() : NotFound();
            }

            var query = _context.LogEntries
                .Where(l => l.EntityType == "Task" && l.EntityId == taskId);

            var totalCount = await query.CountAsync();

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
                    OldValues = l.OldValues,
                    NewValues = l.NewValues,
                    ChangedFields = l.ChangedFields,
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

            var response = new PaginatedResponse<LogEntryResponseDto>
            {
                Items = logs,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };

            return Ok(response);
        }
    }
}
