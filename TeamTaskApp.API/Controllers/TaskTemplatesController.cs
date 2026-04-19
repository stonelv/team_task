using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using TeamTaskApp.API.Services;
using TaskModel = TeamTaskApp.API.Models.Task;
using TaskStatus = TeamTaskApp.API.Models.TaskStatus;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TaskTemplatesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogService _logService;

        public TaskTemplatesController(AppDbContext context, ILogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskTemplateResponseDto>>> GetTemplates(string? search = null)
        {
            var userId = GetCurrentUserId();

            var query = _context.TaskTemplates
                .Include(tt => tt.CreatedBy)
                .Include(tt => tt.Tags)
                .Include(tt => tt.SubTasks)
                .Where(tt => tt.CreatedById == userId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(tt => 
                    tt.Title.Contains(search) || 
                    (tt.Description != null && tt.Description.Contains(search)) ||
                    tt.Tags.Any(t => t.Name.Contains(search)));
            }

            var templates = await query
                .OrderByDescending(tt => tt.CreatedAt)
                .Select(tt => new TaskTemplateResponseDto
                {
                    Id = tt.Id,
                    Title = tt.Title,
                    Description = tt.Description,
                    Priority = tt.Priority,
                    CreatedAt = tt.CreatedAt,
                    UpdatedAt = tt.UpdatedAt,
                    CreatedBy = new UserResponseDto
                    {
                        Id = tt.CreatedBy.Id,
                        Username = tt.CreatedBy.Username,
                        Email = tt.CreatedBy.Email,
                        CreatedAt = tt.CreatedBy.CreatedAt
                    },
                    Tags = tt.Tags.Select(t => t.Name).ToList(),
                    SubTasks = tt.SubTasks.OrderBy(st => st.Order).Select(st => new SubTaskResponseDto
                    {
                        Id = st.Id,
                        Title = st.Title,
                        Order = st.Order
                    }).ToList()
                })
                .ToListAsync();

            return Ok(templates);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TaskTemplateResponseDto>> GetTemplate(int id)
        {
            var userId = GetCurrentUserId();

            var template = await _context.TaskTemplates
                .Include(tt => tt.CreatedBy)
                .Include(tt => tt.Tags)
                .Include(tt => tt.SubTasks)
                .Where(tt => tt.Id == id && tt.CreatedById == userId)
                .Select(tt => new TaskTemplateResponseDto
                {
                    Id = tt.Id,
                    Title = tt.Title,
                    Description = tt.Description,
                    Priority = tt.Priority,
                    CreatedAt = tt.CreatedAt,
                    UpdatedAt = tt.UpdatedAt,
                    CreatedBy = new UserResponseDto
                    {
                        Id = tt.CreatedBy.Id,
                        Username = tt.CreatedBy.Username,
                        Email = tt.CreatedBy.Email,
                        CreatedAt = tt.CreatedBy.CreatedAt
                    },
                    Tags = tt.Tags.Select(t => t.Name).ToList(),
                    SubTasks = tt.SubTasks.OrderBy(st => st.Order).Select(st => new SubTaskResponseDto
                    {
                        Id = st.Id,
                        Title = st.Title,
                        Order = st.Order
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (template == null)
            {
                return NotFound();
            }

            return Ok(template);
        }

        [HttpPost]
        public async Task<ActionResult<TaskTemplateResponseDto>> CreateTemplate(CreateTaskTemplateDto dto)
        {
            var userId = GetCurrentUserId();

            var template = new TaskTemplate
            {
                Title = dto.Title,
                Description = dto.Description,
                Priority = dto.Priority,
                CreatedById = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.TaskTemplates.Add(template);
            await _context.SaveChangesAsync();

            if (dto.Tags != null && dto.Tags.Count > 0)
            {
                foreach (var tagName in dto.Tags.Distinct())
                {
                    var tag = new TaskTemplateTag
                    {
                        TaskTemplateId = template.Id,
                        Name = tagName
                    };
                    _context.TaskTemplateTags.Add(tag);
                }
                await _context.SaveChangesAsync();
            }

            if (dto.SubTasks != null && dto.SubTasks.Count > 0)
            {
                var order = 0;
                foreach (var subTaskDto in dto.SubTasks)
                {
                    var subTask = new TaskTemplateSubTask
                    {
                        TaskTemplateId = template.Id,
                        Title = subTaskDto.Title,
                        Order = subTaskDto.Order > 0 ? subTaskDto.Order : order++
                    };
                    _context.TaskTemplateSubTasks.Add(subTask);
                }
                await _context.SaveChangesAsync();
            }

            await _logService.LogAsync(LogAction.Create, "TaskTemplate", template.Id, userId, $"Created task template: {template.Title}");

            var response = await _context.TaskTemplates
                .Include(tt => tt.CreatedBy)
                .Include(tt => tt.Tags)
                .Include(tt => tt.SubTasks)
                .Where(tt => tt.Id == template.Id)
                .Select(tt => new TaskTemplateResponseDto
                {
                    Id = tt.Id,
                    Title = tt.Title,
                    Description = tt.Description,
                    Priority = tt.Priority,
                    CreatedAt = tt.CreatedAt,
                    UpdatedAt = tt.UpdatedAt,
                    CreatedBy = new UserResponseDto
                    {
                        Id = tt.CreatedBy.Id,
                        Username = tt.CreatedBy.Username,
                        Email = tt.CreatedBy.Email,
                        CreatedAt = tt.CreatedBy.CreatedAt
                    },
                    Tags = tt.Tags.Select(t => t.Name).ToList(),
                    SubTasks = tt.SubTasks.OrderBy(st => st.Order).Select(st => new SubTaskResponseDto
                    {
                        Id = st.Id,
                        Title = st.Title,
                        Order = st.Order
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetTemplate), new { id = template.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTemplate(int id, UpdateTaskTemplateDto dto)
        {
            var userId = GetCurrentUserId();

            var template = await _context.TaskTemplates
                .Include(tt => tt.Tags)
                .Include(tt => tt.SubTasks)
                .FirstOrDefaultAsync(tt => tt.Id == id && tt.CreatedById == userId);

            if (template == null)
            {
                return NotFound();
            }

            template.Title = dto.Title;
            template.Description = dto.Description;
            template.Priority = dto.Priority;
            template.UpdatedAt = DateTime.UtcNow;

            if (dto.Tags != null)
            {
                var existingTags = template.Tags.ToList();
                var newTagNames = dto.Tags.Distinct().ToList();

                foreach (var existingTag in existingTags)
                {
                    if (!newTagNames.Contains(existingTag.Name))
                    {
                        _context.TaskTemplateTags.Remove(existingTag);
                    }
                }

                foreach (var tagName in newTagNames)
                {
                    if (!existingTags.Any(t => t.Name == tagName))
                    {
                        var tag = new TaskTemplateTag
                        {
                            TaskTemplateId = template.Id,
                            Name = tagName
                        };
                        _context.TaskTemplateTags.Add(tag);
                    }
                }
            }

            if (dto.SubTasks != null)
            {
                var existingSubTasks = template.SubTasks.ToList();

                foreach (var existingSubTask in existingSubTasks)
                {
                    _context.TaskTemplateSubTasks.Remove(existingSubTask);
                }

                var order = 0;
                foreach (var subTaskDto in dto.SubTasks)
                {
                    var subTask = new TaskTemplateSubTask
                    {
                        TaskTemplateId = template.Id,
                        Title = subTaskDto.Title,
                        Order = subTaskDto.Order > 0 ? subTaskDto.Order : order++
                    };
                    _context.TaskTemplateSubTasks.Add(subTask);
                }
            }

            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Update, "TaskTemplate", template.Id, userId, $"Updated task template: {template.Title}");

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTemplate(int id)
        {
            var userId = GetCurrentUserId();

            var template = await _context.TaskTemplates
                .FirstOrDefaultAsync(tt => tt.Id == id && tt.CreatedById == userId);

            if (template == null)
            {
                return NotFound();
            }

            var templateTitle = template.Title;

            _context.TaskTemplates.Remove(template);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Delete, "TaskTemplate", id, userId, $"Deleted task template: {templateTitle}");

            return NoContent();
        }

        [HttpPost("{id}/apply")]
        public async Task<ActionResult<TaskResponseDto>> ApplyTemplate(int id, ApplyTemplateDto dto)
        {
            var userId = GetCurrentUserId();

            var template = await _context.TaskTemplates
                .Include(tt => tt.Tags)
                .Include(tt => tt.SubTasks)
                .FirstOrDefaultAsync(tt => tt.Id == id && tt.CreatedById == userId);

            if (template == null)
            {
                return NotFound();
            }

            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == dto.ProjectId);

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

            var taskTitle = dto.Title ?? template.Title;
            var taskDescription = dto.Description ?? template.Description;
            var taskPriority = dto.Priority ?? template.Priority;

            var task = new TaskModel
            {
                Title = taskTitle,
                Description = taskDescription,
                Priority = taskPriority,
                DueDate = dto.DueDate,
                ProjectId = dto.ProjectId,
                CreatedById = userId,
                AssignedToId = dto.AssignedToId,
                Status = TaskStatus.Todo
            };

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Create, "Task", task.Id, userId, 
                $"Created task from template '{template.Title}': {task.Title}");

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

            return Created($"/api/tasks/{task.Id}", response);
        }
    }
}
