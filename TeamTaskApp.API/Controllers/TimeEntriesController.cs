using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using TeamTaskApp.API.Services;
using TaskModel = TeamTaskApp.API.Models.Task;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TimeEntriesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogService _logService;

        public TimeEntriesController(AppDbContext context, ILogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        private async Task<bool> IsProjectMember(int projectId, int userId)
        {
            return await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);
        }

        private async Task<bool> IsProjectOwner(int projectId, int userId)
        {
            return await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId && pm.Role == ProjectRole.Owner);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TimeEntryResponseDto>>> GetTimeEntries(
            [FromQuery] int? projectId,
            [FromQuery] int? userId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var currentUserId = GetCurrentUserId();

            var query = _context.TimeEntries
                .Include(te => te.Project)
                .Include(te => te.Task)
                .Include(te => te.User)
                .AsQueryable();

            if (projectId.HasValue)
            {
                if (!await IsProjectMember(projectId.Value, currentUserId))
                {
                    return Forbid();
                }
                query = query.Where(te => te.ProjectId == projectId.Value);
            }
            else
            {
                var userProjectIds = await _context.ProjectMembers
                    .Where(pm => pm.UserId == currentUserId)
                    .Select(pm => pm.ProjectId)
                    .ToListAsync();
                query = query.Where(te => userProjectIds.Contains(te.ProjectId));
            }

            if (userId.HasValue)
            {
                query = query.Where(te => te.UserId == userId.Value);
            }

            if (startDate.HasValue)
            {
                query = query.Where(te => te.StartTime >= startDate.Value.ToUniversalTime());
            }

            if (endDate.HasValue)
            {
                query = query.Where(te => te.StartTime <= endDate.Value.ToUniversalTime());
            }

            var totalCount = await query.CountAsync();
            var entries = await query
                .OrderByDescending(te => te.StartTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(te => new TimeEntryResponseDto
                {
                    Id = te.Id,
                    ProjectId = te.ProjectId,
                    ProjectName = te.Project.Name,
                    TaskId = te.TaskId,
                    TaskTitle = te.Task != null ? te.Task.Title : null,
                    UserId = te.UserId,
                    Username = te.User.Username,
                    StartTime = te.StartTime,
                    EndTime = te.EndTime,
                    Duration = te.Duration,
                    Description = te.Description,
                    CreatedAt = te.CreatedAt,
                    UpdatedAt = te.UpdatedAt
                })
                .ToListAsync();

            Response.Headers.Append("X-Total-Count", totalCount.ToString());
            Response.Headers.Append("X-Total-Pages", ((int)Math.Ceiling((double)totalCount / pageSize)).ToString());

            return Ok(entries);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TimeEntryResponseDto>> GetTimeEntry(int id)
        {
            var currentUserId = GetCurrentUserId();

            var timeEntry = await _context.TimeEntries
                .Include(te => te.Project)
                .Include(te => te.Task)
                .Include(te => te.User)
                .FirstOrDefaultAsync(te => te.Id == id);

            if (timeEntry == null)
            {
                return NotFound();
            }

            if (!await IsProjectMember(timeEntry.ProjectId, currentUserId))
            {
                return Forbid();
            }

            var response = new TimeEntryResponseDto
            {
                Id = timeEntry.Id,
                ProjectId = timeEntry.ProjectId,
                ProjectName = timeEntry.Project.Name,
                TaskId = timeEntry.TaskId,
                TaskTitle = timeEntry.Task != null ? timeEntry.Task.Title : null,
                UserId = timeEntry.UserId,
                Username = timeEntry.User.Username,
                StartTime = timeEntry.StartTime,
                EndTime = timeEntry.EndTime,
                Duration = timeEntry.Duration,
                Description = timeEntry.Description,
                CreatedAt = timeEntry.CreatedAt,
                UpdatedAt = timeEntry.UpdatedAt
            };

            return Ok(response);
        }

        [HttpPost("start")]
        public async Task<ActionResult<TimeEntryResponseDto>> StartTimeEntry(StartTimeEntryDto dto)
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsProjectMember(dto.ProjectId, currentUserId))
            {
                return Forbid();
            }

            if (dto.TaskId.HasValue)
            {
                var task = await _context.Tasks
                    .FirstOrDefaultAsync(t => t.Id == dto.TaskId.Value && t.ProjectId == dto.ProjectId);
                if (task == null)
                {
                    return BadRequest(new { message = "Task not found in the project" });
                }
            }

            var existingActiveEntry = await _context.TimeEntries
                .FirstOrDefaultAsync(te => te.UserId == currentUserId && te.EndTime == null);
            if (existingActiveEntry != null)
            {
                return BadRequest(new { message = "You already have an active time entry. Please end it first." });
            }

            var timeEntry = new TimeEntry
            {
                ProjectId = dto.ProjectId,
                TaskId = dto.TaskId,
                UserId = currentUserId,
                StartTime = DateTime.UtcNow,
                Description = dto.Description
            };

            _context.TimeEntries.Add(timeEntry);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Create, "TimeEntry", timeEntry.Id, currentUserId, 
                $"Started time tracking for project: {timeEntry.ProjectId}");

            var response = new TimeEntryResponseDto
            {
                Id = timeEntry.Id,
                ProjectId = timeEntry.ProjectId,
                ProjectName = (await _context.Projects.FindAsync(timeEntry.ProjectId))!.Name,
                TaskId = timeEntry.TaskId,
                TaskTitle = timeEntry.TaskId.HasValue ? (await _context.Tasks.FindAsync(timeEntry.TaskId))?.Title : null,
                UserId = timeEntry.UserId,
                Username = (await _context.Users.FindAsync(timeEntry.UserId))!.Username,
                StartTime = timeEntry.StartTime,
                EndTime = timeEntry.EndTime,
                Duration = timeEntry.Duration,
                Description = timeEntry.Description,
                CreatedAt = timeEntry.CreatedAt,
                UpdatedAt = timeEntry.UpdatedAt
            };

            return CreatedAtAction(nameof(GetTimeEntry), new { id = timeEntry.Id }, response);
        }

        [HttpPost("{id}/end")]
        public async Task<IActionResult> EndTimeEntry(int id)
        {
            var currentUserId = GetCurrentUserId();

            var timeEntry = await _context.TimeEntries.FindAsync(id);
            if (timeEntry == null)
            {
                return NotFound();
            }

            if (timeEntry.UserId != currentUserId)
            {
                return Forbid();
            }

            if (timeEntry.EndTime.HasValue)
            {
                return BadRequest(new { message = "This time entry is already ended" });
            }

            timeEntry.EndTime = DateTime.UtcNow;
            timeEntry.Duration = timeEntry.EndTime.Value - timeEntry.StartTime;
            timeEntry.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Update, "TimeEntry", timeEntry.Id, currentUserId, 
                $"Ended time tracking for project: {timeEntry.ProjectId}");

            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<TimeEntryResponseDto>> CreateTimeEntry(CreateTimeEntryDto dto)
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsProjectMember(dto.ProjectId, currentUserId))
            {
                return Forbid();
            }

            if (dto.TaskId.HasValue)
            {
                var task = await _context.Tasks
                    .FirstOrDefaultAsync(t => t.Id == dto.TaskId.Value && t.ProjectId == dto.ProjectId);
                if (task == null)
                {
                    return BadRequest(new { message = "Task not found in the project" });
                }
            }

            if (dto.EndTime <= dto.StartTime)
            {
                return BadRequest(new { message = "End time must be after start time" });
            }

            var timeEntry = new TimeEntry
            {
                ProjectId = dto.ProjectId,
                TaskId = dto.TaskId,
                UserId = currentUserId,
                StartTime = dto.StartTime.ToUniversalTime(),
                EndTime = dto.EndTime.ToUniversalTime(),
                Duration = dto.EndTime.ToUniversalTime() - dto.StartTime.ToUniversalTime(),
                Description = dto.Description
            };

            _context.TimeEntries.Add(timeEntry);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Create, "TimeEntry", timeEntry.Id, currentUserId, 
                $"Created time entry for project: {timeEntry.ProjectId}");

            var response = new TimeEntryResponseDto
            {
                Id = timeEntry.Id,
                ProjectId = timeEntry.ProjectId,
                ProjectName = (await _context.Projects.FindAsync(timeEntry.ProjectId))!.Name,
                TaskId = timeEntry.TaskId,
                TaskTitle = timeEntry.TaskId.HasValue ? (await _context.Tasks.FindAsync(timeEntry.TaskId))?.Title : null,
                UserId = timeEntry.UserId,
                Username = (await _context.Users.FindAsync(timeEntry.UserId))!.Username,
                StartTime = timeEntry.StartTime,
                EndTime = timeEntry.EndTime,
                Duration = timeEntry.Duration,
                Description = timeEntry.Description,
                CreatedAt = timeEntry.CreatedAt,
                UpdatedAt = timeEntry.UpdatedAt
            };

            return CreatedAtAction(nameof(GetTimeEntry), new { id = timeEntry.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTimeEntry(int id, UpdateTimeEntryDto dto)
        {
            var currentUserId = GetCurrentUserId();

            var timeEntry = await _context.TimeEntries.FindAsync(id);
            if (timeEntry == null)
            {
                return NotFound();
            }

            if (timeEntry.UserId != currentUserId)
            {
                return Forbid();
            }

            if (dto.TaskId.HasValue)
            {
                var task = await _context.Tasks
                    .FirstOrDefaultAsync(t => t.Id == dto.TaskId.Value && t.ProjectId == dto.ProjectId);
                if (task == null)
                {
                    return BadRequest(new { message = "Task not found in the project" });
                }
            }

            if (dto.EndTime <= dto.StartTime)
            {
                return BadRequest(new { message = "End time must be after start time" });
            }

            timeEntry.ProjectId = dto.ProjectId;
            timeEntry.TaskId = dto.TaskId;
            timeEntry.StartTime = dto.StartTime.ToUniversalTime();
            timeEntry.EndTime = dto.EndTime.ToUniversalTime();
            timeEntry.Duration = dto.EndTime.ToUniversalTime() - dto.StartTime.ToUniversalTime();
            timeEntry.Description = dto.Description;
            timeEntry.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Update, "TimeEntry", timeEntry.Id, currentUserId, 
                $"Updated time entry for project: {timeEntry.ProjectId}");

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTimeEntry(int id)
        {
            var currentUserId = GetCurrentUserId();

            var timeEntry = await _context.TimeEntries.FindAsync(id);
            if (timeEntry == null)
            {
                return NotFound();
            }

            if (timeEntry.UserId != currentUserId)
            {
                return Forbid();
            }

            _context.TimeEntries.Remove(timeEntry);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Delete, "TimeEntry", id, currentUserId, 
                $"Deleted time entry for project: {timeEntry.ProjectId}");

            return NoContent();
        }

        [HttpGet("summary")]
        public async Task<ActionResult<ProjectTimeSummaryDto>> GetSummary(
            [FromQuery] int projectId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsProjectMember(projectId, currentUserId))
            {
                return Forbid();
            }

            var project = await _context.Projects.FindAsync(projectId);
            if (project == null)
            {
                return NotFound();
            }

            var query = _context.TimeEntries
                .Where(te => te.ProjectId == projectId && te.EndTime.HasValue);

            if (startDate.HasValue)
            {
                query = query.Where(te => te.StartTime >= startDate.Value.ToUniversalTime());
            }

            if (endDate.HasValue)
            {
                query = query.Where(te => te.StartTime <= endDate.Value.ToUniversalTime());
            }

            var entries = await query
                .Include(te => te.User)
                .ToListAsync();

            var summary = new ProjectTimeSummaryDto
            {
                ProjectId = projectId,
                ProjectName = project.Name,
                TotalHours = entries.Aggregate(TimeSpan.Zero, (sum, te) => sum + te.Duration!.Value),
                EntryCount = entries.Count
            };

            summary.ByUser = entries
                .GroupBy(te => te.UserId)
                .Select(g => new TimeEntrySummaryDto
                {
                    UserId = g.Key,
                    Username = g.First().User.Username,
                    TotalHours = g.Aggregate(TimeSpan.Zero, (sum, te) => sum + te.Duration!.Value),
                    EntryCount = g.Count()
                })
                .OrderByDescending(s => s.TotalHours)
                .ToList();

            summary.ByDate = entries
                .GroupBy(te => te.StartTime.Date)
                .Select(g => new TimeEntrySummaryDto
                {
                    Date = g.Key,
                    TotalHours = g.Aggregate(TimeSpan.Zero, (sum, te) => sum + te.Duration!.Value),
                    EntryCount = g.Count()
                })
                .OrderByDescending(s => s.Date)
                .ToList();

            return Ok(summary);
        }

        [HttpGet("export")]
        public async Task<IActionResult> ExportCsv(
            [FromQuery] int projectId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var currentUserId = GetCurrentUserId();

            if (!await IsProjectMember(projectId, currentUserId))
            {
                return Forbid();
            }

            var query = _context.TimeEntries
                .Where(te => te.ProjectId == projectId && te.EndTime.HasValue);

            if (startDate.HasValue)
            {
                query = query.Where(te => te.StartTime >= startDate.Value.ToUniversalTime());
            }

            if (endDate.HasValue)
            {
                query = query.Where(te => te.StartTime <= endDate.Value.ToUniversalTime());
            }

            var entries = await query
                .Include(te => te.User)
                .Include(te => te.Task)
                .OrderByDescending(te => te.StartTime)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Date,User,Task,Start Time,End Time,Duration (hours),Description");

            foreach (var entry in entries)
            {
                var duration = entry.Duration!.Value.TotalHours;
                sb.AppendLine($"{entry.StartTime:yyyy-MM-dd},{entry.User.Username},{entry.Task?.Title ?? ""}," +
                    $"{entry.StartTime:yyyy-MM-dd HH:mm:ss},{entry.EndTime:yyyy-MM-dd HH:mm:ss}," +
                    $"{duration:F2},{entry.Description?.Replace(",", ";") ?? ""}");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = $"time_entries_{projectId}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(bytes, "text/csv", fileName);
        }
    }
}
