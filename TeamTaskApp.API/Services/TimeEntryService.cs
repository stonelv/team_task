using Microsoft.EntityFrameworkCore;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;
using System.Text;

namespace TeamTaskApp.API.Services
{
    public class TimeEntryService : ITimeEntryService
    {
        private readonly AppDbContext _context;

        public TimeEntryService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<TimeEntryResponse> CreateTimeEntryAsync(int userId, CreateTimeEntryRequest request)
        {
            // 检查用户是否是项目成员
            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == request.ProjectId && pm.UserId == userId);

            if (!isMember)
                throw new UnauthorizedAccessException("您不是该项目的成员");

            var timeEntry = new TimeEntry
            {
                ProjectId = request.ProjectId,
                TaskId = request.TaskId,
                UserId = userId,
                StartTime = request.StartTime.ToUniversalTime(),
                EndTime = request.EndTime?.ToUniversalTime(),
                DurationMinutes = request.DurationMinutes ?? CalculateDuration(request.StartTime, request.EndTime),
                Description = request.Description
            };

            if (timeEntry.EndTime.HasValue)
            {
                timeEntry.DurationMinutes = CalculateDuration(timeEntry.StartTime, timeEntry.EndTime);
            }

            _context.TimeEntries.Add(timeEntry);
            await _context.SaveChangesAsync();

            return await MapToTimeEntryResponse(timeEntry);
        }

        public async Task<TimeEntryResponse> UpdateTimeEntryAsync(int userId, int timeEntryId, UpdateTimeEntryRequest request)
        {
            var timeEntry = await _context.TimeEntries.FindAsync(timeEntryId);
            if (timeEntry == null)
                throw new KeyNotFoundException("工时记录不存在");

            // 检查权限：只能修改自己的记录
            if (timeEntry.UserId != userId)
                throw new UnauthorizedAccessException("您只能修改自己的工时记录");

            if (request.TaskId.HasValue)
            {
                // 检查任务是否属于同一项目
                var task = await _context.Tasks.FindAsync(request.TaskId.Value);
                if (task != null && task.ProjectId != timeEntry.ProjectId)
                    throw new InvalidOperationException("任务不属于该项目");
                timeEntry.TaskId = request.TaskId;
            }

            if (request.StartTime.HasValue)
                timeEntry.StartTime = request.StartTime.Value.ToUniversalTime();

            if (request.EndTime.HasValue)
            {
                timeEntry.EndTime = request.EndTime.Value.ToUniversalTime();
                timeEntry.DurationMinutes = CalculateDuration(timeEntry.StartTime, timeEntry.EndTime);
            }

            if (request.DurationMinutes.HasValue)
                timeEntry.DurationMinutes = request.DurationMinutes.Value;

            if (request.Description != null)
                timeEntry.Description = request.Description;

            timeEntry.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return await MapToTimeEntryResponse(timeEntry);
        }

        public async Task<bool> DeleteTimeEntryAsync(int userId, int timeEntryId)
        {
            var timeEntry = await _context.TimeEntries.FindAsync(timeEntryId);
            if (timeEntry == null)
                return false;

            // 检查权限：只能删除自己的记录
            if (timeEntry.UserId != userId)
                throw new UnauthorizedAccessException("您只能删除自己的工时记录");

            _context.TimeEntries.Remove(timeEntry);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<TimeEntryResponse> GetTimeEntryByIdAsync(int userId, int timeEntryId)
        {
            var timeEntry = await _context.TimeEntries.FindAsync(timeEntryId);
            if (timeEntry == null)
                throw new KeyNotFoundException("工时记录不存在");

            // 检查权限
            await CheckViewPermission(userId, timeEntry.ProjectId);

            return await MapToTimeEntryResponse(timeEntry);
        }

        public async Task<PaginatedResponse<TimeEntryResponse>> GetTimeEntriesAsync(int userId, TimeEntryQueryParameters parameters)
        {
            var query = _context.TimeEntries.AsQueryable();

            // 应用权限过滤：只能查看自己参与的项目
            var userProjects = await _context.ProjectMembers
                .Where(pm => pm.UserId == userId)
                .Select(pm => pm.ProjectId)
                .ToListAsync();

            query = query.Where(te => userProjects.Contains(te.ProjectId));

            // 应用过滤条件
            if (parameters.ProjectId.HasValue)
            {
                await CheckViewPermission(userId, parameters.ProjectId.Value);
                query = query.Where(te => te.ProjectId == parameters.ProjectId.Value);
            }

            if (parameters.UserId.HasValue)
                query = query.Where(te => te.UserId == parameters.UserId.Value);

            if (parameters.TaskId.HasValue)
                query = query.Where(te => te.TaskId == parameters.TaskId.Value);

            if (parameters.StartDate.HasValue)
                query = query.Where(te => te.StartTime >= parameters.StartDate.Value.ToUniversalTime());

            if (parameters.EndDate.HasValue)
                query = query.Where(te => te.StartTime <= parameters.EndDate.Value.ToUniversalTime());

            // 计算总数
            var totalCount = await query.CountAsync();

            // 分页
            var timeEntries = await query
                .OrderByDescending(te => te.StartTime)
                .Skip((parameters.PageNumber - 1) * parameters.PageSize)
                .Take(parameters.PageSize)
                .ToListAsync();

            var responses = new List<TimeEntryResponse>();
            foreach (var entry in timeEntries)
            {
                responses.Add(await MapToTimeEntryResponse(entry));
            }

            return new PaginatedResponse<TimeEntryResponse>
            {
                Items = responses,
                TotalCount = totalCount,
                PageNumber = parameters.PageNumber,
                PageSize = parameters.PageSize
            };
        }

        public async Task<TimeEntryResponse> StartTimerAsync(int userId, StartTimerRequest request)
        {
            // 检查用户是否是项目成员
            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == request.ProjectId && pm.UserId == userId);

            if (!isMember)
                throw new UnauthorizedAccessException("您不是该项目的成员");

            // 检查是否有正在运行的计时器
            var activeTimer = await _context.TimeEntries
                .FirstOrDefaultAsync(te => te.UserId == userId && te.IsActive);

            if (activeTimer != null)
                throw new InvalidOperationException("您已有一个正在运行的计时器，请先结束它");

            var timeEntry = new TimeEntry
            {
                ProjectId = request.ProjectId,
                TaskId = request.TaskId,
                UserId = userId,
                StartTime = DateTime.UtcNow,
                Description = request.Description,
                IsActive = true
            };

            _context.TimeEntries.Add(timeEntry);
            await _context.SaveChangesAsync();

            return await MapToTimeEntryResponse(timeEntry);
        }

        public async Task<TimeEntryResponse> EndTimerAsync(int userId, EndTimerRequest request)
        {
            var activeTimer = await _context.TimeEntries
                .FirstOrDefaultAsync(te => te.UserId == userId && te.IsActive);

            if (activeTimer == null)
                throw new InvalidOperationException("没有正在运行的计时器");

            activeTimer.EndTime = DateTime.UtcNow;
            activeTimer.DurationMinutes = CalculateDuration(activeTimer.StartTime, activeTimer.EndTime);
            activeTimer.IsActive = false;
            activeTimer.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(request.Description))
                activeTimer.Description = request.Description;

            await _context.SaveChangesAsync();

            return await MapToTimeEntryResponse(activeTimer);
        }

        public async Task<TimeEntryResponse?> GetActiveTimerAsync(int userId)
        {
            var activeTimer = await _context.TimeEntries
                .FirstOrDefaultAsync(te => te.UserId == userId && te.IsActive);

            return activeTimer != null ? await MapToTimeEntryResponse(activeTimer) : null;
        }

        public async Task<IEnumerable<DailySummaryResponse>> GetDailySummaryAsync(int userId, int? projectId, DateTime startDate, DateTime endDate)
        {
            var query = _context.TimeEntries
                .Where(te => te.StartTime >= startDate.ToUniversalTime() && 
                            te.StartTime <= endDate.ToUniversalTime() &&
                            te.EndTime.HasValue);

            // 应用权限过滤
            var userProjects = await _context.ProjectMembers
                .Where(pm => pm.UserId == userId)
                .Select(pm => pm.ProjectId)
                .ToListAsync();

            query = query.Where(te => userProjects.Contains(te.ProjectId));

            if (projectId.HasValue)
            {
                await CheckViewPermission(userId, projectId.Value);
                query = query.Where(te => te.ProjectId == projectId.Value);
            }

            var summaries = await query
                .GroupBy(te => te.StartTime!.Value.Date)
                .Select(g => new DailySummaryResponse
                {
                    Date = g.Key,
                    TotalMinutes = g.Sum(te => te.DurationMinutes ?? 0),
                    EntryCount = g.Count()
                })
                .OrderBy(s => s.Date)
                .ToListAsync();

            return summaries;
        }

        public async Task<IEnumerable<MemberSummaryResponse>> GetMemberSummaryAsync(int userId, int projectId, DateTime? startDate, DateTime? endDate)
        {
            // 检查权限
            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);

            if (!isMember)
                throw new UnauthorizedAccessException("您不是该项目的成员");

            var query = _context.TimeEntries
                .Where(te => te.ProjectId == projectId && te.EndTime.HasValue);

            if (startDate.HasValue)
                query = query.Where(te => te.StartTime >= startDate.Value.ToUniversalTime());

            if (endDate.HasValue)
                query = query.Where(te => te.StartTime <= endDate.Value.ToUniversalTime());

            var summaries = await query
                .GroupBy(te => te.UserId)
                .Select(g => new MemberSummaryResponse
                {
                    UserId = g.Key,
                    TotalMinutes = g.Sum(te => te.DurationMinutes ?? 0),
                    EntryCount = g.Count()
                })
                .OrderByDescending(s => s.TotalMinutes)
                .ToListAsync();

            // 补充用户名
            foreach (var summary in summaries)
            {
                var user = await _context.Users.FindAsync(summary.UserId);
                summary.UserName = user?.Username ?? "未知用户";
            }

            return summaries;
        }

        public async Task<byte[]> ExportToCsvAsync(int userId, TimeEntryQueryParameters parameters)
        {
            // 获取所有符合条件的记录（不分页）
            var tempParams = new TimeEntryQueryParameters
            {
                ProjectId = parameters.ProjectId,
                UserId = parameters.UserId,
                TaskId = parameters.TaskId,
                StartDate = parameters.StartDate,
                EndDate = parameters.EndDate,
                PageNumber = 1,
                PageSize = int.MaxValue
            };

            var result = await GetTimeEntriesAsync(userId, tempParams);

            var csvBuilder = new StringBuilder();
            csvBuilder.AppendLine("ID,项目,任务,用户,开始时间,结束时间,时长(分钟),备注,创建时间");

            foreach (var entry in result.Items)
            {
                csvBuilder.AppendLine($"{entry.Id},{entry.ProjectName},{entry.TaskTitle ?? ""},{entry.UserName}," +
                    $"{entry.StartTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""}," +
                    $"{entry.EndTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""}," +
                    $"{entry.DurationMinutes ?? 0},{entry.Description ?? ""}," +
                    $"{entry.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")}");
            }

            return Encoding.UTF8.GetBytes(csvBuilder.ToString());
        }

        private async Task CheckViewPermission(int userId, int projectId)
        {
            var isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);

            if (!isMember)
                throw new UnauthorizedAccessException("您没有查看该项目工时的权限");
        }

        private async Task<TimeEntryResponse> MapToTimeEntryResponse(TimeEntry timeEntry)
        {
            var project = await _context.Projects.FindAsync(timeEntry.ProjectId);
            var user = await _context.Users.FindAsync(timeEntry.UserId);
            TaskModel? task = null;
            
            if (timeEntry.TaskId.HasValue)
                task = await _context.Tasks.FindAsync(timeEntry.TaskId.Value);

            return new TimeEntryResponse
            {
                Id = timeEntry.Id,
                ProjectId = timeEntry.ProjectId,
                ProjectName = project?.Name ?? "未知项目",
                TaskId = timeEntry.TaskId,
                TaskTitle = task?.Title,
                UserId = timeEntry.UserId,
                UserName = user?.Username ?? "未知用户",
                StartTime = timeEntry.StartTime?.ToLocalTime(),
                EndTime = timeEntry.EndTime?.ToLocalTime(),
                DurationMinutes = timeEntry.DurationMinutes,
                Description = timeEntry.Description,
                IsActive = timeEntry.IsActive,
                CreatedAt = timeEntry.CreatedAt.ToLocalTime(),
                UpdatedAt = timeEntry.UpdatedAt.ToLocalTime()
            };
        }

        private static int? CalculateDuration(DateTime? startTime, DateTime? endTime)
        {
            if (startTime == null || endTime == null)
                return null;

            return (int)Math.Round((endTime.Value - startTime.Value).TotalMinutes);
        }
    }
}