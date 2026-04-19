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
        private DateTime? _lastCheckTime = null;

        public TaskReminderService(IServiceProvider serviceProvider, ILogger<TaskReminderService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Task Reminder Service starting...");
            _lastCheckTime = DateTime.UtcNow;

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
                var currentCheckTime = DateTime.UtcNow;
                var previousCheckTime = _lastCheckTime ?? currentCheckTime;

                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await ProcessRemindersAsync(context, previousCheckTime, currentCheckTime, stoppingToken);

                _lastCheckTime = currentCheckTime;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking for due tasks");
            }
        }

        public async System.Threading.Tasks.Task ProcessRemindersAsync(
            AppDbContext context,
            DateTime previousCheckTime,
            DateTime currentCheckTime,
            CancellationToken stoppingToken = default)
        {
            var tasks = await context.Tasks
                .Include(t => t.AssignedTo)
                .Where(t => t.DueDate.HasValue &&
                            t.Status != TaskStatusModel.Completed &&
                            t.DueDate.Value > currentCheckTime)
                .ToListAsync(stoppingToken);

            foreach (var task in tasks)
            {
                var dueDate = task.DueDate.Value;
                var timeUntilDueNow = dueDate - currentCheckTime;
                var timeUntilDueLastCheck = dueDate - previousCheckTime;

                if (ShouldTrigger24HourReminder(timeUntilDueLastCheck, timeUntilDueNow))
                {
                    await CreateReminderIfNotExistsAsync(context, task, NotificationType.TaskDueIn24Hours, "24小时");
                }

                if (ShouldTrigger1HourReminder(timeUntilDueLastCheck, timeUntilDueNow))
                {
                    await CreateReminderIfNotExistsAsync(context, task, NotificationType.TaskDueIn1Hour, "1小时");
                }
            }

            await context.SaveChangesAsync(stoppingToken);
        }

        public bool ShouldTrigger24HourReminder(TimeSpan timeUntilDueLastCheck, TimeSpan timeUntilDueNow)
        {
            const double hours24 = 24.0;
            return timeUntilDueLastCheck.TotalHours > hours24 && timeUntilDueNow.TotalHours <= hours24;
        }

        public bool ShouldTrigger1HourReminder(TimeSpan timeUntilDueLastCheck, TimeSpan timeUntilDueNow)
        {
            const double hours1 = 1.0;
            return timeUntilDueLastCheck.TotalHours > hours1 && timeUntilDueNow.TotalHours <= hours1;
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
