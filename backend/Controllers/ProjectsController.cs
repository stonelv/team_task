using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.DTOs;
using TeamTask.Api.Models;
using TeamTask.Api.Services;

namespace TeamTask.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProjectsController : ControllerBase
    {
        private readonly TeamTaskDbContext _context;
        private readonly IOperationLogService _logService;

        public ProjectsController(TeamTaskDbContext context, IOperationLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProjectResponse>>> GetProjects()
        {
            var userId = GetCurrentUserId();
            var projects = await _context.Projects
                .Include(p => p.Members)
                    .ThenInclude(m => m.User)
                .Where(p => p.Members.Any(m => m.UserId == userId))
                .Select(p => new ProjectResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    Members = p.Members.Select(m => new ProjectMemberResponse
                    {
                        UserId = m.UserId,
                        Username = m.User!.Username,
                        Role = m.Role.ToString()
                    }).ToList()
                })
                .ToListAsync();

            return Ok(projects);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ProjectResponse>> GetProject(int id)
        {
            var userId = GetCurrentUserId();
            var project = await _context.Projects
                .Include(p => p.Members)
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(p => p.Id == id && p.Members.Any(m => m.UserId == userId));

            if (project == null)
            {
                return NotFound();
            }

            var response = new ProjectResponse
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedAt = project.CreatedAt,
                UpdatedAt = project.UpdatedAt,
                Members = project.Members.Select(m => new ProjectMemberResponse
                {
                    UserId = m.UserId,
                    Username = m.User!.Username,
                    Role = m.Role.ToString()
                }).ToList()
            };

            return Ok(response);
        }

        [HttpPost]
        public async Task<ActionResult<ProjectResponse>> CreateProject(CreateProjectRequest request)
        {
            var userId = GetCurrentUserId();

            var project = new Project
            {
                Name = request.Name,
                Description = request.Description
            };

            project.Members.Add(new ProjectMember
            {
                UserId = userId,
                Role = ProjectRole.Owner
            });

            _context.Projects.Add(project);
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Create, $"Created project: {project.Name}", nameof(Project), project.Id, userId);

            return CreatedAtAction(nameof(GetProject), new { id = project.Id }, new ProjectResponse
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedAt = project.CreatedAt
            });
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateProject(int id, UpdateProjectRequest request)
        {
            var userId = GetCurrentUserId();
            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id && p.Members.Any(m => m.UserId == userId && m.Role == ProjectRole.Owner));

            if (project == null)
            {
                return NotFound();
            }

            project.Name = request.Name;
            project.Description = request.Description;
            project.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Update, $"Updated project: {project.Name}", nameof(Project), project.Id, userId);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteProject(int id)
        {
            var userId = GetCurrentUserId();
            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id && p.Members.Any(m => m.UserId == userId && m.Role == ProjectRole.Owner));

            if (project == null)
            {
                return NotFound();
            }

            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.Delete, $"Deleted project: {project.Name}", nameof(Project), project.Id, userId);

            return NoContent();
        }

        [HttpPost("{id}/members")]
        public async Task<ActionResult> InviteMember(int id, InviteMemberRequest request)
        {
            var userId = GetCurrentUserId();
            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id && p.Members.Any(m => m.UserId == userId && m.Role == ProjectRole.Owner));

            if (project == null)
            {
                return NotFound();
            }

            var userToInvite = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
            if (userToInvite == null)
            {
                return NotFound("User not found");
            }

            if (project.Members.Any(m => m.UserId == userToInvite.Id))
            {
                return BadRequest("User is already a member of the project");
            }

            if (!Enum.TryParse<ProjectRole>(request.Role, true, out var role))
            {
                role = ProjectRole.Member;
            }

            project.Members.Add(new ProjectMember
            {
                UserId = userToInvite.Id,
                Role = role
            });

            project.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.InviteMember, $"Invited user {userToInvite.Username} to project", nameof(Project), project.Id, userId);

            return NoContent();
        }

        [HttpDelete("{id}/members/{userIdToRemove}")]
        public async Task<ActionResult> RemoveMember(int id, int userIdToRemove)
        {
            var userId = GetCurrentUserId();
            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id && p.Members.Any(m => m.UserId == userId && m.Role == ProjectRole.Owner));

            if (project == null)
            {
                return NotFound();
            }

            var memberToRemove = project.Members.FirstOrDefault(m => m.UserId == userIdToRemove);
            if (memberToRemove == null)
            {
                return NotFound("Member not found");
            }

            if (memberToRemove.Role == ProjectRole.Owner && project.Members.Count(m => m.Role == ProjectRole.Owner) <= 1)
            {
                return BadRequest("Cannot remove the last owner of the project");
            }

            project.Members.Remove(memberToRemove);
            project.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _logService.LogOperationAsync(OperationType.RemoveMember, $"Removed user from project", nameof(Project), project.Id, userId);

            return NoContent();
        }
    }
}
