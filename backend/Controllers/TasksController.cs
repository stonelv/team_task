using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.DTOs;
using TeamTask.Api.Models;
using TeamTask.Api.Services;
using TaskStatus = TeamTask.Api.Models.TaskStatus;

namespace TeamTask.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly TeamTaskDbContext _context;
        private readonly IOperationLogService _logService;

        public TasksController(TeamTaskDbContext context, IOperationLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskResponse>>> GetTasks(
            [FromQuery] int? projectId,
            [FromQuery] string? status,
            [FromQuery] string? priority,
            [FromQuery] int? assigneeId,
            [FromQuery] string? search)
        {
            var userId = GetCurrentUserId();
            var query = _context.TaskItems
                .Include(t => t.Project)
                .Include(t => t.Assignee)
                .Include(t => t.Creator)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.User)
                .Where(t => t.Project.Members.Any(m => m.UserId == userId));

            if (projectId.HasValue)
            {
                query = query.Where(t => t.ProjectId == projectId.Value);
            }

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<TeamTask.Api.Models.TaskStatus>(status, true, out var taskStatus))
            {
                query = query.Where(t => t.Status == taskStatus);
            }

            if (!string.IsNullOrEmpty(priority) && Enum.TryParse<TaskPriority>(priority, true, out var taskPriority))
            {
                query = query.Where(t => t.Priority == taskPriority);
            }

            if (assigneeId.HasValue)
            {
                query = query.Where(t => t.AssigneeId == assigneeId.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(t => t.Title.Contains(search) || t.Description.Contains(search));
            }

            var tasks = await query
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new TaskResponse
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Status = t.Status.ToString(),
                    Priority = t.Priority.ToString(),
                    DueDate = t.DueDate,
                    CreatedAt = t.CreatedAt,
                    UpdatedAt = t.UpdatedAt,
                    ProjectId = t.ProjectId,
                    ProjectName = t.Project!.Name,
                    Assignee = t.Assignee != null ? new SimpleUserResponse { Id = t.Assignee.Id, Username = t.Assignee.Username, Email = t.Assignee.Email } : null,
                    Creator = t.Creator != null ? new SimpleUserResponse { Id = t.Creator.Id, Username = t.Creator.Username, Email = t.Creator.Email } : null,
                    Comments = t.Comments.Select(c => new TaskCommentResponse
                    {
                        Id = c.Id,
                        Content = c.Content,
                        CreatedAt = c.CreatedAt,
                        User = c.User != null ? new SimpleUserResponse { Id = c.User.Id, Username = c.User.Username, Email = c.User.Email } : null
                    }).ToList()
                })
                .ToListAsync();

            return Ok(tasks);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TaskResponse>> GetTask(int id)
        {
            var userId = GetCurrentUserId();
            var task = await _context.TaskItems
                .Include(t => t.Project)
                .Include(t => t.Assignee)
                .Include(t => t.Creator)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(t => t.Id == id && t.Project.Members.Any(m => m.UserId == userId));

            if (task == null)
            {
                return NotFound();
            }

            var response = new TaskResponse
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status.ToString(),
                Priority = task.Priority.ToString(),
                DueDate = task.DueDate,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt,
                ProjectId = task.ProjectId,
                ProjectName = task.Project!.Name,
                Assignee = task.Assignee != null ? new SimpleUserResponse { Id = task.Assignee.Id, Username = task.Assignee.Username, Email = task.Assignee.Email } : null,
                Creator = task.Creator != null ? new SimpleUserResponse { Id = task.Creator.Id, Username = task.Creator.Username, Email = task.Creator.Email } : null,
                Comments = task.Comments.Select(c => new TaskCommentResponse
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    User = c.User != null ? new SimpleUserResponse { Id = c.User.Id, Username = c.User.Username, Email = c.User.Email } : null
                }).ToList()
            };

            return Ok(response);
        }

        [HttpPost]
        public async Task<ActionResult<TaskResponse>> CreateTask(CreateTaskRequest request)
        {
            var userId = GetCurrentUserId();

            // Check if user has access to the project
            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == request.ProjectId && p.Members.Any(m => m.UserId == userId));

            if (project == null)
            {
                return NotFound("Project not found or access denied");
            }

            var task = new TaskItem
            {
                Title = request.Title,
                Description = request.Description,
                Priority = Enum.TryParse<TaskPriority>(request.Priority, true, out var priority) ? priority : TaskPriority.Medium,
                DueDate = request.DueDate,
                ProjectId = request.ProjectId,
                AssigneeId = request.AssigneeId,
                CreatorId = userId
            };

            _context.TaskItems.Add(task);
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Create, $"Created task: {task.Title}", nameof(TaskItem), task.Id, userId);

            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, new TaskResponse
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status.ToString(),
                Priority = task.Priority.ToString(),
                DueDate = task.DueDate,
                CreatedAt = task.CreatedAt,
                ProjectId = task.ProjectId,
                ProjectName = project.Name,
                Creator = new SimpleUserResponse { Id = userId, Username = User.Identity.Name ?? "", Email = "" }
            });
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateTask(int id, UpdateTaskRequest request)
        {
            var userId = GetCurrentUserId();
            var task = await _context.TaskItems
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == id && t.Project.Members.Any(m => m.UserId == userId));

            if (task == null)
            {
                return NotFound();
            }

            task.Title = request.Title;
            task.Description = request.Description;
            task.Status = Enum.TryParse<TeamTask.Api.Models.TaskStatus>(request.Status, true, out var status) ? status : TeamTask.Api.Models.TaskStatus.Todo;
            task.Priority = Enum.TryParse<TaskPriority>(request.Priority, true, out var priority) ? priority : TaskPriority.Medium;
            task.DueDate = request.DueDate;
            task.AssigneeId = request.AssigneeId;
            task.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Update, $"Updated task: {task.Title}", nameof(TaskItem), task.Id, userId);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteTask(int id)
        {
            var userId = GetCurrentUserId();
            var task = await _context.TaskItems
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == id && t.Project.Members.Any(m => m.UserId == userId && m.Role == ProjectRole.Owner));

            if (task == null)
            {
                return NotFound();
            }

            _context.TaskItems.Remove(task);
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Delete, $"Deleted task: {task.Title}", nameof(TaskItem), task.Id, userId);

            return NoContent();
        }

        [HttpPost("{id}/comments")]
        public async Task<ActionResult<TaskCommentResponse>> AddComment(int id, TaskCommentRequest request)
        {
            var userId = GetCurrentUserId();
            var task = await _context.TaskItems
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == id && t.Project.Members.Any(m => m.UserId == userId));

            if (task == null)
            {
                return NotFound();
            }

            var comment = new TaskComment
            {
                TaskId = id,
                UserId = userId,
                Content = request.Content
            };

            _context.TaskComments.Add(comment);
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Comment, $"Added comment to task: {task.Title}", nameof(TaskItem), task.Id, userId);

            var user = await _context.Users.FindAsync(userId);
            return Ok(new TaskCommentResponse
            {
                Id = comment.Id,
                Content = comment.Content,
                CreatedAt = comment.CreatedAt,
                User = user != null ? new SimpleUserResponse { Id = user.Id, Username = user.Username, Email = user.Email } : null
            });
        }
    }
}
