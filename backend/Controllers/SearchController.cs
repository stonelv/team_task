using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.DTOs;
using TeamTask.Api.Models;

namespace TeamTask.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SearchController : ControllerBase
    {
        private readonly TeamTaskDbContext _context;

        public SearchController(TeamTaskDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        }

        [HttpGet]
        public async Task<ActionResult> GlobalSearch([FromQuery] string query)
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrEmpty(query))
            {
                return BadRequest("Query parameter is required");
            }

            var projects = await _context.Projects
                .Where(p => p.Members.Any(m => m.UserId == userId) &&
                           (p.Name.Contains(query) || p.Description.Contains(query)))
                .Select(p => new
                {
                    Type = "Project",
                    p.Id,
                    p.Name,
                    p.Description,
                    p.CreatedAt
                })
                .ToListAsync();

            var tasks = await _context.TaskItems
                .Where(t => t.Project.Members.Any(m => m.UserId == userId) &&
                           (t.Title.Contains(query) || t.Description.Contains(query)))
                .Select(t => new
                {
                    Type = "Task",
                    t.Id,
                    t.Title,
                    t.Description,
                    t.Status,
                    t.Project.Name,
                    t.CreatedAt
                })
                .ToListAsync();

            var users = await _context.Users
                .Where(u => (u.Username.Contains(query) || u.Email.Contains(query)))
                .Select(u => new
                {
                    Type = "User",
                    u.Id,
                    u.Username,
                    u.Email,
                    u.CreatedAt
                })
                .ToListAsync();

            return Ok(new
            {
                Projects = projects,
                Tasks = tasks,
                Users = users
            });
        }
    }
}
