using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using TeamTaskApp.API.Services;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProjectsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogService _logService;

        public ProjectsController(AppDbContext context, ILogService logService)
        {
            _context = context;
            _logService = logService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProjectResponseDto>>> GetProjects()
        {
            var userId = GetCurrentUserId();

            var projects = await _context.Projects
                .Where(p => p.Members.Any(m => m.UserId == userId))
                .Select(p => new ProjectResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CreatedAt = p.CreatedAt,
                    TaskCount = p.Tasks.Count,
                    Members = p.Members.Select(m => new ProjectMemberDto
                    {
                        UserId = m.UserId,
                        Username = m.User.Username,
                        Email = m.User.Email,
                        Role = m.Role,
                        JoinedAt = m.JoinedAt
                    }).ToList()
                })
                .ToListAsync();

            return Ok(projects);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ProjectResponseDto>> GetProject(int id)
        {
            var userId = GetCurrentUserId();

            var project = await _context.Projects
                .Where(p => p.Id == id && p.Members.Any(m => m.UserId == userId))
                .Select(p => new ProjectResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CreatedAt = p.CreatedAt,
                    TaskCount = p.Tasks.Count,
                    Members = p.Members.Select(m => new ProjectMemberDto
                    {
                        UserId = m.UserId,
                        Username = m.User.Username,
                        Email = m.User.Email,
                        Role = m.Role,
                        JoinedAt = m.JoinedAt
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (project == null)
            {
                return NotFound();
            }

            return Ok(project);
        }

        [HttpPost]
        public async Task<ActionResult<ProjectResponseDto>> CreateProject(CreateProjectDto dto)
        {
            var userId = GetCurrentUserId();

            var project = new Project
            {
                Name = dto.Name,
                Description = dto.Description
            };

            _context.Projects.Add(project);
            await _context.SaveChangesAsync();

            var projectMember = new ProjectMember
            {
                ProjectId = project.Id,
                UserId = userId,
                Role = ProjectRole.Owner
            };

            _context.ProjectMembers.Add(projectMember);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Create, "Project", project.Id, userId, $"Created project: {project.Name}");

            var response = new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedAt = project.CreatedAt,
                TaskCount = 0,
                Members = new List<ProjectMemberDto>
                {
                    new ProjectMemberDto
                    {
                        UserId = userId,
                        Username = (await _context.Users.FindAsync(userId))!.Username,
                        Email = (await _context.Users.FindAsync(userId))!.Email,
                        Role = ProjectRole.Owner,
                        JoinedAt = projectMember.JoinedAt
                    }
                }
            };

            return CreatedAtAction(nameof(GetProject), new { id = project.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProject(int id, UpdateProjectDto dto)
        {
            var userId = GetCurrentUserId();

            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
            {
                return NotFound();
            }

            var member = project.Members.FirstOrDefault(m => m.UserId == userId);
            if (member == null || member.Role != ProjectRole.Owner)
            {
                return Forbid();
            }

            project.Name = dto.Name;
            project.Description = dto.Description;

            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Update, "Project", project.Id, userId, $"Updated project: {project.Name}");

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProject(int id)
        {
            var userId = GetCurrentUserId();

            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
            {
                return NotFound();
            }

            var member = project.Members.FirstOrDefault(m => m.UserId == userId);
            if (member == null || member.Role != ProjectRole.Owner)
            {
                return Forbid();
            }

            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Delete, "Project", id, userId, $"Deleted project: {project.Name}");

            return NoContent();
        }

        [HttpPost("{id}/members")]
        public async Task<IActionResult> InviteMember(int id, InviteMemberDto dto)
        {
            var userId = GetCurrentUserId();

            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
            {
                return NotFound();
            }

            var currentMember = project.Members.FirstOrDefault(m => m.UserId == userId);
            if (currentMember == null || currentMember.Role != ProjectRole.Owner)
            {
                return Forbid();
            }

            var userToInvite = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (userToInvite == null)
            {
                return BadRequest(new { message = "User not found" });
            }

            if (project.Members.Any(m => m.UserId == userToInvite.Id))
            {
                return BadRequest(new { message = "User is already a member" });
            }

            var newMember = new ProjectMember
            {
                ProjectId = project.Id,
                UserId = userToInvite.Id,
                Role = dto.Role
            };

            _context.ProjectMembers.Add(newMember);
            await _context.SaveChangesAsync();

            await _logService.LogAsync(LogAction.Create, "ProjectMember", newMember.Id, userId, 
                $"Invited {userToInvite.Username} to project: {project.Name}");

            return Ok();
        }

        [HttpDelete("{id}/members/{userId}")]
        public async Task<IActionResult> RemoveMember(int id, int userId)
        {
            var currentUserId = GetCurrentUserId();

            var project = await _context.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (project == null)
            {
                return NotFound();
            }

            var currentMember = project.Members.FirstOrDefault(m => m.UserId == currentUserId);
            if (currentMember == null || currentMember.Role != ProjectRole.Owner)
            {
                return Forbid();
            }

            var memberToRemove = project.Members.FirstOrDefault(m => m.UserId == userId);
            if (memberToRemove == null)
            {
                return NotFound();
            }

            if (memberToRemove.Role == ProjectRole.Owner && project.Members.Count(m => m.Role == ProjectRole.Owner) <= 1)
            {
                return BadRequest(new { message = "Cannot remove the only owner" });
            }

            _context.ProjectMembers.Remove(memberToRemove);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);
            await _logService.LogAsync(LogAction.Delete, "ProjectMember", memberToRemove.Id, currentUserId, 
                $"Removed {user?.Username} from project: {project.Name}");

            return NoContent();
        }
    }
}
