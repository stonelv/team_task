using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using TaskStatusModel = TeamTaskApp.API.Models.TaskStatus;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        [HttpGet("summary")]
        public async Task<ActionResult<ReportSummaryDto>> GetSummary(
            int? projectId = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var userId = GetCurrentUserId();

            var query = _context.Tasks
                .Include(t => t.AssignedTo)
                .Where(t => t.Project.Members.Any(m => m.UserId == userId));

            if (projectId.HasValue)
            {
                query = query.Where(t => t.ProjectId == projectId.Value);
            }

            if (startDate.HasValue)
            {
                query = query.Where(t => t.CreatedAt >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                var end = endDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(t => t.CreatedAt <= end);
            }

            var tasks = await query.ToListAsync();

            var memberReports = tasks
                .GroupBy(t => t.AssignedToId ?? 0)
                .Select(g =>
                {
                    var assignedTo = g.FirstOrDefault(t => t.AssignedTo != null)?.AssignedTo;
                    var memberTasks = g.ToList();

                    return new MemberReportDto
                    {
                        UserId = g.Key,
                        Username = assignedTo?.Username ?? "未分配",
                        TotalTasks = memberTasks.Count,
                        CompletedTasks = memberTasks.Count(t => t.Status == TaskStatusModel.Completed),
                        InProgressTasks = memberTasks.Count(t => t.Status == TaskStatusModel.InProgress),
                        TodoTasks = memberTasks.Count(t => t.Status == TaskStatusModel.Todo),
                        EstimatedHours = memberTasks.Sum(t => t.EstimatedHours ?? 0),
                        ActualHours = memberTasks.Sum(t => t.ActualHours ?? 0),
                        CompletionRate = memberTasks.Count > 0
                            ? (double)memberTasks.Count(t => t.Status == TaskStatusModel.Completed) / memberTasks.Count * 100
                            : 0
                    };
                })
                .OrderByDescending(m => m.TotalTasks)
                .ToList();

            var totalTasks = tasks.Count;
            var completedTasks = tasks.Count(t => t.Status == TaskStatusModel.Completed);

            var summary = new ReportSummaryDto
            {
                TotalTasks = totalTasks,
                CompletedTasks = completedTasks,
                InProgressTasks = tasks.Count(t => t.Status == TaskStatusModel.InProgress),
                TodoTasks = tasks.Count(t => t.Status == TaskStatusModel.Todo),
                TotalEstimatedHours = tasks.Sum(t => t.EstimatedHours ?? 0),
                TotalActualHours = tasks.Sum(t => t.ActualHours ?? 0),
                CompletionRate = totalTasks > 0 ? (double)completedTasks / totalTasks * 100 : 0,
                MemberReports = memberReports
            };

            return Ok(summary);
        }
    }
}
