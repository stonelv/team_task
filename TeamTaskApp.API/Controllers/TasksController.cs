using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using TeamTaskApp.API.Services;
using TaskModel = TeamTaskApp.API.Models.Task;
using TaskStatusModel = TeamTaskApp.API.Models.TaskStatus;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogService _logService;

        public TasksController(AppDbContext context, ILogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        private Dictionary<string, object?> GetTaskValues(TaskModel task)
        {
            return new Dictionary<string, object?>
            {
                { "Title", task.Title },
                { "Description", task.Description },
                { "Status", task.Status.ToString() },
                { "Priority", task.Priority.ToString() },
                { "DueDate", task.DueDate },
                { "AssignedToId", task.AssignedToId },
                { "ProjectId", task.ProjectId }
            };
        }

        private (List<string> changedFields, Dictionary<string, object?> oldValues, Dictionary<string, object?> newValues) 
            CompareTaskChanges(TaskModel oldTask, UpdateTaskDto newDto)
        {
            var changedFields = new List<string>();
            var oldValues = new Dictionary<string, object?>();
            var newValues = new Dictionary<string, object?>();

            if (oldTask.Title != newDto.Title)
            {
                changedFields.Add("Title");
                oldValues["Title"] = oldTask.Title;
                newValues["Title"] = newDto.Title;
            }

            if (oldTask.Description != newDto.Description)
            {
                changedFields.Add("Description");
                oldValues["Description"] = oldTask.Description;
                newValues["Description"] = newDto.Description;
            }

            if (oldTask.Status != newDto.Status)
            {
                changedFields.Add("Status");
                oldValues["Status"] = oldTask.Status.ToString();
                newValues["Status"] = newDto.Status.ToString();
            }

            if (oldTask.Priority != newDto.Priority)
            {
                changedFields.Add("Priority");
                oldValues["Priority"] = oldTask.Priority.ToString();
                newValues["Priority"] = newDto.Priority.ToString();
            }

            if (oldTask.DueDate != newDto.DueDate)
            {
                changedFields.Add("DueDate");
                oldValues["DueDate"] = oldTask.DueDate;
                newValues["DueDate"] = newDto.DueDate;
            }

            if (oldTask.AssignedToId != newDto.AssignedToId)
            {
                changedFields.Add("AssignedToId");
                oldValues["AssignedToId"] = oldTask.AssignedToId;
                newValues["AssignedToId"] = newDto.AssignedToId;
            }

            return (changedFields, oldValues, newValues);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskResponseDto>>> GetTasks(
            int? projectId = null,
            TaskStatusModel? status = null,
            TaskPriority? priority = null,
            int? assignedToId = null,
            string? search = null)
        {
            var userId = GetCurrentUserId();

            var query = _context.Tasks
                .Where(t => t.Project.Members.Any(m => m.UserId == userId))
                .AsQueryable();

            if (projectId.HasValue)
            {
                query = query.Where(t => t.ProjectId == projectId.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(t => t.Status == status.Value);
            }

            if (priority.HasValue)
            {
                query = query.Where(t => t.Priority == priority.Value);
            }

            if (assignedToId.HasValue)
            {
                query = query.Where(t => t.AssignedToId == assignedToId.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(t => t.Title.Contains(search) || t.Description != null && t.Description.Contains(search));
            }

            var tasks = await query
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new TaskResponseDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Status = t.Status,
                    Priority = t.Priority,
                    DueDate = t.DueDate,
                    CreatedAt = t.CreatedAt,
                    ProjectId = t.ProjectId,
                    ProjectName = t.Project.Name,
                    AssignedTo = t.AssignedTo != null ? new UserResponseDto
                    {
                        Id = t.AssignedTo.Id,
                        Username = t.AssignedTo.Username,
                        Email = t.AssignedTo.Email,
                        CreatedAt = t.AssignedTo.CreatedAt
                    } : null,
                    CreatedBy = new UserResponseDto
                    {
                        Id = t.CreatedBy.Id,
                        Username = t.CreatedBy.Username,
                        Email = t.CreatedBy.Email,
                        CreatedAt = t.CreatedBy.CreatedAt
                    },
                    CommentCount = t.Comments.Count
                })
                .ToListAsync();

            return Ok(tasks);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TaskResponseDto>> GetTask(int id)
        {
            var userId = GetCurrentUserId();

            var task = await _context.Tasks
                .Where(t => t.Id == id && t.Project.Members.Any(m => m.UserId == userId))
                .Select(t => new TaskResponseDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Status = t.Status,
                    Priority = t.Priority,
                    DueDate = t.DueDate,
                    CreatedAt = t.CreatedAt,
                    ProjectId = t.ProjectId,
                    ProjectName = t.Project.Name,
                    AssignedTo = t.AssignedTo != null ? new UserResponseDto
                    {
                        Id = t.AssignedTo.Id,
                        Username = t.AssignedTo.Username,
                        Email = t.AssignedTo.Email,
                        CreatedAt = t.AssignedTo.CreatedAt
                    } : null,
                    CreatedBy = new UserResponseDto
                    {
                        Id = t.CreatedBy.Id,
                        Username = t.CreatedBy.Username,
                        Email = t.CreatedBy.Email,
                        CreatedAt = t.CreatedBy.CreatedAt
                    },
                    CommentCount = t.Comments.Count
                })
                .FirstOrDefaultAsync();

            if (task == null)
            {
                return NotFound();
            }

            return Ok(task);
        }

        [HttpPost("project/{projectId}")]
        public async Task<ActionResult<TaskResponseDto>> CreateTask(int projectId, CreateTaskDto dto)
        {
            var userId = GetCurrentUserId();

            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == projectId);

            if (project == null)
            {
                return NotFound();
            }

            if (!project.Members.Any(m => m.UserId == userId))
            {
                return Forbid();
            }

            if (dto.AssignedToId.HasValue && !project.Members.Any(m => m.UserId == dto.AssignedToId.Value))
            {
                return BadRequest(new { message = "Assigned user is not a member of this project" });
            }

            var task = new TaskModel
            {
                Title = dto.Title,
                Description = dto.Description,
                Priority = dto.Priority,
                DueDate = dto.DueDate,
                ProjectId = projectId,
                CreatedById = userId,
                AssignedToId = dto.AssignedToId
            };

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            var newValues = GetTaskValues(task);
            await _logService.LogWithChangesAsync(
                LogAction.Create, 
                "Task", 
                task.Id, 
                userId,
                newValues: newValues,
                details: $"Created task: {task.Title}"
            );

            var response = await _context.Tasks
                .Where(t => t.Id == task.Id)
                .Select(t => new TaskResponseDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Status = t.Status,
                    Priority = t.Priority,
                    DueDate = t.DueDate,
                    CreatedAt = t.CreatedAt,
                    ProjectId = t.ProjectId,
                    ProjectName = t.Project.Name,
                    AssignedTo = t.AssignedTo != null ? new UserResponseDto
                    {
                        Id = t.AssignedTo.Id,
                        Username = t.AssignedTo.Username,
                        Email = t.AssignedTo.Email,
                        CreatedAt = t.AssignedTo.CreatedAt
                    } : null,
                    CreatedBy = new UserResponseDto
                    {
                        Id = t.CreatedBy.Id,
                        Username = t.CreatedBy.Username,
                        Email = t.CreatedBy.Email,
                        CreatedAt = t.CreatedBy.CreatedAt
                    },
                    CommentCount = t.Comments.Count
                })
                .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, UpdateTaskDto dto)
        {
            var userId = GetCurrentUserId();

            var task = await _context.Tasks
                .Include(t => t.Project)
                .ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
            {
                return NotFound();
            }

            if (!task.Project.Members.Any(m => m.UserId == userId))
            {
                return Forbid();
            }

            if (dto.AssignedToId.HasValue && !task.Project.Members.Any(m => m.UserId == dto.AssignedToId.Value))
            {
                return BadRequest(new { message = "Assigned user is not a member of this project" });
            }

            var oldTask = new TaskModel
            {
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                DueDate = task.DueDate,
                AssignedToId = task.AssignedToId
            };

            var (changedFields, oldValues, newValues) = CompareTaskChanges(oldTask, dto);

            task.Title = dto.Title;
            task.Description = dto.Description;
            task.Status = dto.Status;
            task.Priority = dto.Priority;
            task.DueDate = dto.DueDate;
            task.AssignedToId = dto.AssignedToId;

            await _context.SaveChangesAsync();

            if (changedFields.Count == 0)
            {
                return NoContent();
            }

            var statusChanged = changedFields.Contains("Status");
            var assignChanged = changedFields.Contains("AssignedToId");

            if (statusChanged)
            {
                var statusOldValue = oldValues.ContainsKey("Status") ? oldValues["Status"]?.ToString() : null;
                var statusNewValue = newValues.ContainsKey("Status") ? newValues["Status"]?.ToString() : null;
                
                await _logService.LogWithChangesAsync(
                    LogAction.StatusChange,
                    "Task",
                    task.Id,
                    userId,
                    oldValues: new Dictionary<string, object?> { { "Status", statusOldValue } },
                    newValues: new Dictionary<string, object?> { { "Status", statusNewValue } },
                    changedFields: new List<string> { "Status" },
                    details: $"Changed task status from {statusOldValue} to {statusNewValue}: {task.Title}"
                );
            }

            if (assignChanged)
            {
                var oldAssignedId = oldValues.ContainsKey("AssignedToId") ? oldValues["AssignedToId"] as int? : null;
                var newAssignedId = newValues.ContainsKey("AssignedToId") ? newValues["AssignedToId"] as int? : null;

                var assignAction = newAssignedId.HasValue ? LogAction.Assign : LogAction.Unassign;
                var assignDetails = newAssignedId.HasValue 
                    ? $"Assigned task to user ID {newAssignedId}: {task.Title}"
                    : $"Unassigned task: {task.Title}";

                await _logService.LogWithChangesAsync(
                    assignAction,
                    "Task",
                    task.Id,
                    userId,
                    oldValues: new Dictionary<string, object?> { { "AssignedToId", oldAssignedId } },
                    newValues: new Dictionary<string, object?> { { "AssignedToId", newAssignedId } },
                    changedFields: new List<string> { "AssignedToId" },
                    details: assignDetails
                );
            }

            var otherFields = changedFields.Where(f => f != "Status" && f != "AssignedToId").ToList();
            if (otherFields.Count > 0)
            {
                var otherOldValues = otherFields.ToDictionary(f => f, f => oldValues.ContainsKey(f) ? oldValues[f] : null);
                var otherNewValues = otherFields.ToDictionary(f => f, f => newValues.ContainsKey(f) ? newValues[f] : null);

                await _logService.LogWithChangesAsync(
                    LogAction.Update,
                    "Task",
                    task.Id,
                    userId,
                    oldValues: otherOldValues,
                    newValues: otherNewValues,
                    changedFields: otherFields,
                    details: $"Updated task fields: {string.Join(", ", otherFields)} - {task.Title}"
                );
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var userId = GetCurrentUserId();

            var task = await _context.Tasks
                .Include(t => t.Project)
                .ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
            {
                return NotFound();
            }

            var member = task.Project.Members.FirstOrDefault(m => m.UserId == userId);
            if (member == null || (member.Role != ProjectRole.Owner && task.CreatedById != userId))
            {
                return Forbid();
            }

            var oldValues = GetTaskValues(task);

            _context.Tasks.Remove(task);
            await _context.SaveChangesAsync();

            await _logService.LogWithChangesAsync(
                LogAction.Delete,
                "Task",
                id,
                userId,
                oldValues: oldValues,
                details: $"Deleted task: {task.Title}"
            );

            return NoContent();
        }

        [HttpGet("{id}/comments")]
        public async Task<ActionResult<IEnumerable<CommentResponseDto>>> GetComments(int id)
        {
            var userId = GetCurrentUserId();

            var task = await _context.Tasks
                .Include(t => t.Project)
                .ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
            {
                return NotFound();
            }

            if (!task.Project.Members.Any(m => m.UserId == userId))
            {
                return Forbid();
            }

            var comments = await _context.Comments
                .Where(c => c.TaskId == id)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new CommentResponseDto
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    User = new UserResponseDto
                    {
                        Id = c.User.Id,
                        Username = c.User.Username,
                        Email = c.User.Email,
                        CreatedAt = c.User.CreatedAt
                    }
                })
                .ToListAsync();

            return Ok(comments);
        }

        [HttpPost("{id}/comments")]
        public async Task<ActionResult<CommentResponseDto>> AddComment(int id, CreateCommentDto dto)
        {
            var userId = GetCurrentUserId();

            var task = await _context.Tasks
                .Include(t => t.Project)
                .ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
            {
                return NotFound();
            }

            if (!task.Project.Members.Any(m => m.UserId == userId))
            {
                return Forbid();
            }

            var comment = new Comment
            {
                Content = dto.Content,
                TaskId = id,
                UserId = userId
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            await _logService.LogWithChangesAsync(
                LogAction.Comment,
                "Task",
                id,
                userId,
                newValues: new Dictionary<string, object?> { { "Comment", dto.Content } },
                details: $"Added comment to task: {task.Title}"
            );

            var response = await _context.Comments
                .Where(c => c.Id == comment.Id)
                .Select(c => new CommentResponseDto
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    User = new UserResponseDto
                    {
                        Id = c.User.Id,
                        Username = c.User.Username,
                        Email = c.User.Email,
                        CreatedAt = c.User.CreatedAt
                    }
                })
                .FirstOrDefaultAsync();

            return Ok(response);
        }
    }
}
