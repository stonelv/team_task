using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;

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

        private async Task<List<int>> GetAccessibleProjectIds(int userId)
        {
            return await _context.ProjectMembers
                .Where(pm => pm.UserId == userId)
                .Select(pm => pm.ProjectId)
                .ToListAsync();
        }

        private async Task<List<int>> GetAccessibleTaskIds(int userId)
        {
            return await _context.Tasks
                .Where(t => t.Project.Members.Any(m => m.UserId == userId))
                .Select(t => t.Id)
                .ToListAsync();
        }

        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<LogEntryResponseDto>>> GetLogs(
            LogAction? action = null,
            string? entityType = null,
            int? entityId = null,
            int? userId = null,
            int page = 1,
            int pageSize = 20)
        {
            var currentUserId = GetCurrentUserId();

            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var accessibleProjectIds = await GetAccessibleProjectIds(currentUserId);
            var accessibleTaskIds = await GetAccessibleTaskIds(currentUserId);

            var query = _context.LogEntries
                .AsQueryable();

            query = query.Where(l =>
                (l.EntityType == "Task" && accessibleTaskIds.Contains(l.EntityId)) ||
                (l.EntityType == "Project" && accessibleProjectIds.Contains(l.EntityId)) ||
                (l.EntityType == "ProjectMember" && _context.ProjectMembers
                    .Any(pm => pm.Id == l.EntityId && accessibleProjectIds.Contains(pm.ProjectId)))
            );

            if (action.HasValue)
            {
                query = query.Where(l => l.Action == action.Value);
            }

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
            LogAction? action = null,
            int page = 1,
            int pageSize = 20)
        {
            var currentUserId = GetCurrentUserId();

            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var task = await _context.Tasks
                .Include(t => t.Project)
                .ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (task == null)
            {
                return NotFound();
            }

            var canAccess = task.Project.Members.Any(m => m.UserId == currentUserId);
            if (!canAccess)
            {
                return Forbid();
            }

            var query = _context.LogEntries
                .Where(l => l.EntityType == "Task" && l.EntityId == taskId);

            if (action.HasValue)
            {
                query = query.Where(l => l.Action == action.Value);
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
    }
}
