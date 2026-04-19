using Microsoft.EntityFrameworkCore;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;
using TaskModel = TeamTaskApp.API.Models.Task;
using TaskStatusModel = TeamTaskApp.API.Models.TaskStatus;

namespace TeamTaskApp.API.Services
{
    /// <summary>
    /// 任务截止提醒服务
    /// 
    /// 核心设计原则：
    /// 1. 每个提醒类型（24小时、1小时）对于每个任务只发送一次
    /// 2. 服务重启后不重复发送历史提醒
    /// 3. 时间跳变时保持一致行为
    /// 4. 跨多阈值区间时，所有应该触发的提醒都被触发
    /// 
    /// 提醒触发规则：
    /// - 24小时提醒：当任务到期时间从 >24小时 变为 <=24小时 时触发
    /// - 1小时提醒：当任务到期时间从 >1小时 变为 <=1小时 时触发
    /// 
    /// 边界场景处理：
    /// 1. 首次启动：不发送历史提醒，只记录当前时间作为检查起点
    /// 2. 服务重启：同样不发送历史提醒（通过数据库去重保证）
    /// 3. 时间向前跳变：正常处理，但跳变过大时谨慎处理
    /// 4. 时间向后跳变：重置检查时间，不发送任何提醒
    /// 5. 到期已过任务：不产生新提醒
    /// 6. 跨多阈值区间：所有应该触发的提醒都触发
    /// </summary>
    public class TaskReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TaskReminderService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);
        
        /// <summary>
        /// 上次检查时间
        /// - null 表示首次启动或重启后尚未进行过检查
        /// </summary>
        private DateTime? _lastCheckTime = null;
        
        /// <summary>
        /// 提醒阈值（小时）
        /// </summary>
        private const double Reminder24HoursThreshold = 24.0;
        private const double Reminder1HourThreshold = 1.0;
        
        /// <summary>
        /// 最大允许的时间跳变（小时）
        /// 超过这个值的时间向前跳变会被视为异常，谨慎处理
        /// </summary>
        private const double MaxAllowedTimeJump = 24.0;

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

        /// <summary>
        /// 检查到期任务并发送提醒
        /// 
        /// 初始化首轮检查策略：
        /// - 首次启动时（_lastCheckTime 为 null）：
        ///   - 只记录当前时间作为检查起点
        ///   - 不发送任何历史提醒
        ///   - 原因：避免服务启动时发送大量历史提醒，造成骚扰
        /// 
        /// 常规检查策略：
        /// - 检查时间跳变情况
        /// - 处理各种边界场景
        /// - 触发应该发送的提醒
        /// </summary>
        private async System.Threading.Tasks.Task CheckForDueTasksAsync(CancellationToken stoppingToken)
        {
            try
            {
                var currentCheckTime = DateTime.UtcNow;

                /// <summary>
                /// 初始化首轮检查策略：
                /// 当 _lastCheckTime 为 null 时（首次启动或重启后）：
                /// 1. 只记录当前时间作为检查起点
                /// 2. 不发送任何历史提醒
                /// 
                /// 设计原因：
                /// - 避免服务启动时发送大量历史提醒
                /// - 重启后不重复发送已经发送过的提醒
                /// - 通过数据库去重机制（CreateReminderIfNotExistsAsync）提供额外保障
                /// </summary>
                if (_lastCheckTime == null)
                {
                    _logger.LogInformation("First check after startup. Recording current time as baseline, not sending any historical reminders.");
                    _lastCheckTime = currentCheckTime;
                    return;
                }

                var previousCheckTime = _lastCheckTime.Value;

                /// <summary>
                /// 时间跳变处理规则：
                /// 
                /// 场景1：时间向后跳变（currentCheckTime < previousCheckTime）
                /// - 可能原因：NTP同步、手动调整时间、夏令时切换
                /// - 处理策略：重置检查时间为当前时间，不发送任何提醒
                /// - 原因：时间倒退时无法准确判断哪些提醒应该触发，避免重复发送
                /// 
                /// 场景2：时间向前跳变过大（超过 MaxAllowedTimeJump）
                /// - 可能原因：服务长时间停机、NTP同步大幅调整
                /// - 处理策略：重置检查时间为当前时间，不发送任何提醒
                /// - 原因：跳变过大时，可能会发送大量历史提醒，谨慎处理
                /// 
                /// 场景3：正常时间流逝
                /// - 处理策略：正常执行提醒检查
                /// </summary>
                if (currentCheckTime < previousCheckTime)
                {
                    _logger.LogWarning(
                        "Time moved backward from {PreviousTime} to {CurrentTime}. Resetting check time, not sending any reminders.",
                        previousCheckTime, currentCheckTime);
                    _lastCheckTime = currentCheckTime;
                    return;
                }

                var timeJump = currentCheckTime - previousCheckTime;
                if (timeJump.TotalHours > MaxAllowedTimeJump)
                {
                    _logger.LogWarning(
                        "Time jumped forward by {JumpHours} hours (from {PreviousTime} to {CurrentTime}), which exceeds the maximum allowed jump of {MaxJumpHours} hours. Resetting check time, not sending any reminders.",
                        timeJump.TotalHours, previousCheckTime, currentCheckTime, MaxAllowedTimeJump);
                    _lastCheckTime = currentCheckTime;
                    return;
                }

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

        /// <summary>
        /// 处理提醒逻辑
        /// 
        /// 跨多阈值区间的一致规则：
        /// - 对于每个任务，独立检查每个提醒阈值
        /// - 阈值检查顺序：从大到小（24小时 -> 1小时）
        /// - 每个阈值的判断互不影响
        /// 
        /// 示例：
        /// - 如果两次检查之间，任务从 25小时后到期 变为 0.5小时后到期
        /// - 会触发 24小时提醒 和 1小时提醒 两个提醒
        /// - 每个提醒只触发一次
        /// 
        /// 到期已过任务处理：
        /// - 只查询到期时间 > 当前时间 的任务
        /// - 到期已过的任务不会产生新提醒
        /// </summary>
        public async System.Threading.Tasks.Task ProcessRemindersAsync(
            AppDbContext context,
            DateTime previousCheckTime,
            DateTime currentCheckTime,
            CancellationToken stoppingToken = default)
        {
            /// <summary>
            /// 到期已过任务处理规则：
            /// - 只查询到期时间 > 当前时间 的任务
            /// - 原因：任务已经到期，再发提醒没有意义
            /// - 例外：如果任务刚刚到期（在两次检查之间），且未发送过提醒，是否需要发送？
            ///   当前策略：不发送，因为任务已经到期
            /// </summary>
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

                /// <summary>
                /// 跨多阈值区间的一致规则：
                /// 1. 独立检查每个阈值
                /// 2. 检查顺序：从大到小（24小时 -> 1小时）
                /// 3. 每个阈值的判断互不影响
                /// 
                /// 这样设计的好处：
                /// - 如果跨越多个阈值，所有应该触发的提醒都被触发
                /// - 每个提醒类型独立判断，互不干扰
                /// - 通过 CreateReminderIfNotExistsAsync 确保只发送一次
                /// </summary>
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

        /// <summary>
        /// 判断是否应该触发24小时提醒
        /// 
        /// 触发条件：
        /// - 上次检查时：距离到期时间 > 24小时
        /// - 当前检查时：距离到期时间 <= 24小时
        /// 
        /// 设计说明：
        /// - 使用"时间穿越"判断，不依赖时间窗口
        /// - 只有在跨越阈值时才触发
        /// - 避免轮询误差
        /// </summary>
        /// <param name="timeUntilDueLastCheck">上次检查时距离到期的时间</param>
        /// <param name="timeUntilDueNow">当前检查时距离到期的时间</param>
        /// <returns>是否应该触发提醒</returns>
        public bool ShouldTrigger24HourReminder(TimeSpan timeUntilDueLastCheck, TimeSpan timeUntilDueNow)
        {
            return timeUntilDueLastCheck.TotalHours > Reminder24HoursThreshold && 
                   timeUntilDueNow.TotalHours <= Reminder24HoursThreshold;
        }

        /// <summary>
        /// 判断是否应该触发1小时提醒
        /// 
        /// 触发条件：
        /// - 上次检查时：距离到期时间 > 1小时
        /// - 当前检查时：距离到期时间 <= 1小时
        /// 
        /// 设计说明：
        /// - 使用"时间穿越"判断，不依赖时间窗口
        /// - 只有在跨越阈值时才触发
        /// - 避免轮询误差
        /// </summary>
        /// <param name="timeUntilDueLastCheck">上次检查时距离到期的时间</param>
        /// <param name="timeUntilDueNow">当前检查时距离到期的时间</param>
        /// <returns>是否应该触发提醒</returns>
        public bool ShouldTrigger1HourReminder(TimeSpan timeUntilDueLastCheck, TimeSpan timeUntilDueNow)
        {
            return timeUntilDueLastCheck.TotalHours > Reminder1HourThreshold && 
                   timeUntilDueNow.TotalHours <= Reminder1HourThreshold;
        }

        /// <summary>
        /// 创建提醒（如果不存在）
        /// 
        /// 去重机制：
        /// - 检查是否已存在相同 TaskId、Type、UserId 的提醒
        /// - 确保每个提醒类型对于每个任务和用户只发送一次
        /// 
        /// 设计说明：
        /// - 提供双重保障：时间穿越判断 + 数据库去重
        /// - 即使时间穿越判断出现问题（例如服务重启），数据库去重也能保证不重复发送
        /// </summary>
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
            else
            {
                _logger.LogDebug($"Reminder already exists for task {task.Id}, type {type}, not creating duplicate.");
            }
        }
    }
}
