using Microsoft.EntityFrameworkCore;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;
using TaskModel = TeamTaskApp.API.Models.Task;
using TaskStatusModel = TeamTaskApp.API.Models.TaskStatus;

namespace TeamTaskApp.API.Services
{
    public class TaskReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TaskReminderService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);

        public TaskReminderService(IServiceProvider serviceProvider, ILogger<TaskReminderService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Task Reminder Service starting...");

            while (!stoppingToken.IsCancellationRequested)
            {
                await CheckForDueTasksAsync(stoppingToken);
                await System.Threading.Tasks.Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("Task Reminder Service stopping...");
        }

        private async System.Threading.Tasks.Task CheckForDueTasksAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var now = DateTime.UtcNow;
                var tasks = await context.Tasks
                    .Include(t => t.AssignedTo)
                    .Where(t => t.DueDate.HasValue &&
                                t.Status != TaskStatusModel.Completed &&
                                t.DueDate.Value > now)
                    .ToListAsync(stoppingToken);

                foreach (var task in tasks)
                {
                    var dueDate = task.DueDate.Value;
                    var timeUntilDue = dueDate - now;
                    
                    const double windowHours = 0.5;
                    
                    if (timeUntilDue.TotalHours <= 24 + windowHours && timeUntilDue.TotalHours > 24 - windowHours)
                    {
                        await CreateReminderIfNotExistsAsync(context, task, NotificationType.TaskDueIn24Hours, "24小时");
                    }
                    else if (timeUntilDue.TotalHours <= 1 + windowHours && timeUntilDue.TotalHours > 1 - windowHours)
                    {
                        await CreateReminderIfNotExistsAsync(context, task, NotificationType.TaskDueIn1Hour, "1小时");
                    }
                }

                await context.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking for due tasks");
            }
        }

        private async System.Threading.Tasks.Task CreateReminderIfNotExistsAsync(AppDbContext context, TaskModel task, NotificationType type, string timeText)
        {
            var userId = task.AssignedToId ?? task.CreatedById;

            var existingNotification = await context.Notifications
                .FirstOrDefaultAsync(n => n.TaskId == task.Id &&
                                           n.Type == type &&
                                           n.UserId == userId);

            if (existingNotification == null)
            {
                var notification = new Notification
                {
                    Type = type,
                    Message = $"任务 \"{task.Title}\" 将在{timeText}后到期",
                    TaskId = task.Id,
                    UserId = userId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };

                context.Notifications.Add(notification);
                _logger.LogInformation($"Created reminder for task {task.Id}: {timeText} before due");
            }
        }
    }
}
