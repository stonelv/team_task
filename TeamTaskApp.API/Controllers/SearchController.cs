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
    public class SearchController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SearchController(AppDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        [HttpGet]
        public async Task<ActionResult<object>> Search(string query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return BadRequest(new { message = "Search query is required" });
            }

            var userId = GetCurrentUserId();

            var projects = await _context.Projects
                .Where(p => p.Members.Any(m => m.UserId == userId) && 
                           (p.Name.Contains(query) || (p.Description != null && p.Description.Contains(query))))
                .Select(p => new
                {
                    Type = "Project",
                    p.Id,
                    p.Name,
                    p.Description,
                    p.CreatedAt
                })
                .ToListAsync();

            var tasks = await _context.Tasks
                .Where(t => t.Project.Members.Any(m => m.UserId == userId) && 
                           (t.Title.Contains(query) || (t.Description != null && t.Description.Contains(query))))
                .Select(t => new
                {
                    Type = "Task",
                    t.Id,
                    t.Title,
                    t.Description,
                    t.Status,
                    t.Priority,
                    t.DueDate,
                    ProjectName = t.Project.Name
                })
                .ToListAsync();

            return Ok(new
            {
                Projects = projects,
                Tasks = tasks
            });
        }
    }
}
