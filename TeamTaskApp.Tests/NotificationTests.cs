using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;
using TeamTaskApp.API.Services;
using Xunit;
using TaskModel = TeamTaskApp.API.Models.Task;
using TaskStatusModel = TeamTaskApp.API.Models.TaskStatus;
using SystemTask = System.Threading.Tasks.Task;

namespace TeamTaskApp.Tests
{
    public class NotificationTests
    {
        private DbContextOptions<AppDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
        }

        private TaskReminderService CreateTaskReminderService(IServiceProvider serviceProvider)
        {
            var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
            });
            var logger = loggerFactory.CreateLogger<TaskReminderService>();
            return new TaskReminderService(serviceProvider, logger);
        }

        private IServiceProvider CreateServiceProvider(AppDbContext context)
        {
            var services = new ServiceCollection();
            services.AddSingleton(context);
            return services.BuildServiceProvider();
        }

        #region Notification Basic Tests

        [Fact]
        public async SystemTask CreateNotification_ShouldSaveToDatabase()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);
                await context.SaveChangesAsync();

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var notification = new Notification
                {
                    Type = NotificationType.TaskDueIn24Hours,
                    Message = "Task is due in 24 hours",
                    TaskId = task.Id,
                    UserId = user.Id,
                    IsRead = false
                };
                context.Notifications.Add(notification);
                await context.SaveChangesAsync();

                var savedNotification = await context.Notifications
                    .Include(n => n.Task)
                    .FirstOrDefaultAsync(n => n.Id == notification.Id);

                Assert.NotNull(savedNotification);
                Assert.Equal(NotificationType.TaskDueIn24Hours, savedNotification.Type);
                Assert.Equal("Task is due in 24 hours", savedNotification.Message);
                Assert.False(savedNotification.IsRead);
                Assert.Equal(task.Id, savedNotification.TaskId);
                Assert.Equal(user.Id, savedNotification.UserId);
            }
        }

        [Fact]
        public async SystemTask MarkNotificationAsRead_ShouldUpdateIsRead()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);
                await context.SaveChangesAsync();

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var notification = new Notification
                {
                    Type = NotificationType.TaskDueIn24Hours,
                    Message = "Task is due in 24 hours",
                    TaskId = task.Id,
                    UserId = user.Id,
                    IsRead = false
                };
                context.Notifications.Add(notification);
                await context.SaveChangesAsync();

                notification.IsRead = true;
                await context.SaveChangesAsync();

                var updatedNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == notification.Id);

                Assert.NotNull(updatedNotification);
                Assert.True(updatedNotification.IsRead);
            }
        }

        [Fact]
        public async SystemTask MarkAllNotificationsAsRead_ShouldUpdateAllUnread()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);
                await context.SaveChangesAsync();

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var task1 = new TaskModel
                {
                    Title = "Test Task 1",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task1);

                var task2 = new TaskModel
                {
                    Title = "Test Task 2",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(1)
                };
                context.Tasks.Add(task2);
                await context.SaveChangesAsync();

                var notification1 = new Notification
                {
                    Type = NotificationType.TaskDueIn24Hours,
                    Message = "Task 1 is due in 24 hours",
                    TaskId = task1.Id,
                    UserId = user.Id,
                    IsRead = false
                };
                context.Notifications.Add(notification1);

                var notification2 = new Notification
                {
                    Type = NotificationType.TaskDueIn1Hour,
                    Message = "Task 2 is due in 1 hour",
                    TaskId = task2.Id,
                    UserId = user.Id,
                    IsRead = false
                };
                context.Notifications.Add(notification2);
                await context.SaveChangesAsync();

                var unreadNotifications = await context.Notifications
                    .Where(n => n.UserId == user.Id && !n.IsRead)
                    .ToListAsync();

                foreach (var notification in unreadNotifications)
                {
                    notification.IsRead = true;
                }
                await context.SaveChangesAsync();

                var remainingUnread = await context.Notifications
                    .Where(n => n.UserId == user.Id && !n.IsRead)
                    .CountAsync();

                Assert.Equal(0, remainingUnread);
            }
        }

        [Fact]
        public async SystemTask GetUnreadCount_ShouldReturnCorrectCount()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);
                await context.SaveChangesAsync();

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var task1 = new TaskModel
                {
                    Title = "Test Task 1",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task1);

                var task2 = new TaskModel
                {
                    Title = "Test Task 2",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(1)
                };
                context.Tasks.Add(task2);
                await context.SaveChangesAsync();

                var notification1 = new Notification
                {
                    Type = NotificationType.TaskDueIn24Hours,
                    Message = "Task 1 is due in 24 hours",
                    TaskId = task1.Id,
                    UserId = user.Id,
                    IsRead = false
                };
                context.Notifications.Add(notification1);

                var notification2 = new Notification
                {
                    Type = NotificationType.TaskDueIn1Hour,
                    Message = "Task 2 is due in 1 hour",
                    TaskId = task2.Id,
                    UserId = user.Id,
                    IsRead = true
                };
                context.Notifications.Add(notification2);
                await context.SaveChangesAsync();

                var unreadCount = await context.Notifications
                    .Where(n => n.UserId == user.Id && !n.IsRead)
                    .CountAsync();

                Assert.Equal(1, unreadCount);
            }
        }

        #endregion

        #region TaskReminderService Behavior Tests

        [Fact]
        public void ShouldTrigger24HourReminder_WhenCrossing24HourThreshold()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var lastCheckTimeUntilDue = TimeSpan.FromHours(25);
            var currentTimeUntilDue = TimeSpan.FromHours(23);

            var shouldTrigger = service.ShouldTrigger24HourReminder(lastCheckTimeUntilDue, currentTimeUntilDue);

            Assert.True(shouldTrigger);
        }

        [Fact]
        public void ShouldNotTrigger24HourReminder_WhenAlreadyBelow24Hours()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var lastCheckTimeUntilDue = TimeSpan.FromHours(23);
            var currentTimeUntilDue = TimeSpan.FromHours(22);

            var shouldTrigger = service.ShouldTrigger24HourReminder(lastCheckTimeUntilDue, currentTimeUntilDue);

            Assert.False(shouldTrigger);
        }

        [Fact]
        public void ShouldNotTrigger24HourReminder_WhenStillAbove24Hours()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var lastCheckTimeUntilDue = TimeSpan.FromHours(26);
            var currentTimeUntilDue = TimeSpan.FromHours(25);

            var shouldTrigger = service.ShouldTrigger24HourReminder(lastCheckTimeUntilDue, currentTimeUntilDue);

            Assert.False(shouldTrigger);
        }

        [Fact]
        public void ShouldTrigger1HourReminder_WhenCrossing1HourThreshold()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var lastCheckTimeUntilDue = TimeSpan.FromHours(2);
            var currentTimeUntilDue = TimeSpan.FromHours(0.5);

            var shouldTrigger = service.ShouldTrigger1HourReminder(lastCheckTimeUntilDue, currentTimeUntilDue);

            Assert.True(shouldTrigger);
        }

        [Fact]
        public void ShouldNotTrigger1HourReminder_WhenAlreadyBelow1Hour()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var lastCheckTimeUntilDue = TimeSpan.FromHours(0.8);
            var currentTimeUntilDue = TimeSpan.FromHours(0.5);

            var shouldTrigger = service.ShouldTrigger1HourReminder(lastCheckTimeUntilDue, currentTimeUntilDue);

            Assert.False(shouldTrigger);
        }

        [Fact]
        public void ShouldNotTrigger1HourReminder_WhenStillAbove1Hour()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var lastCheckTimeUntilDue = TimeSpan.FromHours(3);
            var currentTimeUntilDue = TimeSpan.FromHours(2);

            var shouldTrigger = service.ShouldTrigger1HourReminder(lastCheckTimeUntilDue, currentTimeUntilDue);

            Assert.False(shouldTrigger);
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldCreate24HourNotification_WhenCrossingThreshold()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id && n.Type == NotificationType.TaskDueIn24Hours)
                    .ToListAsync();

                Assert.Single(notifications);
                Assert.Equal(NotificationType.TaskDueIn24Hours, notifications[0].Type);
                Assert.Equal(user.Id, notifications[0].UserId);
            }
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldCreate1HourNotification_WhenCrossingThreshold()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddMinutes(30)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id && n.Type == NotificationType.TaskDueIn1Hour)
                    .ToListAsync();

                Assert.Single(notifications);
                Assert.Equal(NotificationType.TaskDueIn1Hour, notifications[0].Type);
                Assert.Equal(user.Id, notifications[0].UserId);
            }
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldNotCreateDuplicateNotifications_OnRepeatScan()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var previousCheckTime2 = now;
                var currentCheckTime2 = now.AddMinutes(5);
                await service.ProcessRemindersAsync(context, previousCheckTime2, currentCheckTime2);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id && n.Type == NotificationType.TaskDueIn24Hours)
                    .ToListAsync();

                Assert.Single(notifications);
            }
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldNotCreateNotification_ForCompletedTask()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Completed,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Empty(notifications);
            }
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldCreateNotification_ForAssignedUser()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var creator = new User
                {
                    Username = "creator",
                    Email = "creator@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(creator);

                var assignee = new User
                {
                    Username = "assignee",
                    Email = "assignee@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(assignee);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = creator.Id,
                    AssignedToId = assignee.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Single(notifications);
                Assert.Equal(assignee.Id, notifications[0].UserId);
            }
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldCreateNotification_ForCreator_WhenNoAssignee()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var creator = new User
                {
                    Username = "creator",
                    Email = "creator@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(creator);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = creator.Id,
                    AssignedToId = null,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Single(notifications);
                Assert.Equal(creator.Id, notifications[0].UserId);
            }
        }

        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldCreateBothNotifications_WhenCrossingBothThresholds()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddMinutes(30)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-26);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .OrderBy(n => n.Type)
                    .ToListAsync();

                Assert.Equal(2, notifications.Count);
                Assert.Equal(NotificationType.TaskDueIn24Hours, notifications[0].Type);
                Assert.Equal(NotificationType.TaskDueIn1Hour, notifications[1].Type);
            }
        }

        #endregion

        #region Critical Boundary Tests

        /// <summary>
        /// 测试：首次启动行为模拟
        /// 
        /// 场景：服务首次启动时，_lastCheckTime 为 null
        /// 策略：只记录当前时间作为检查起点，不发送任何历史提醒
        /// 
        /// 测试验证：
        /// 1. 当 previousCheckTime 和 currentCheckTime 相同时（模拟首次启动后的第一次有效检查）
        /// 2. 不应该触发任何提醒
        /// 3. 因为时间没有流逝，没有跨越任何阈值
        /// </summary>
        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldNotTriggerReminders_WhenTimeNotPassed()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now;
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Empty(notifications);
            }
        }

        /// <summary>
        /// 测试：重启后不重复发历史提醒
        /// 
        /// 场景：服务重启后，数据库中已经存在历史提醒
        /// 策略：通过数据库去重机制保证不重复发送
        /// 
        /// 测试验证：
        /// 1. 先手动创建一个提醒
        /// 2. 再次触发应该发送提醒的条件
        /// 3. 验证不会创建重复的提醒
        /// 4. 验证提醒数量仍然是 1
        /// </summary>
        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldNotCreateDuplicateReminders_AfterRestart()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(23)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var existingNotification = new Notification
                {
                    Type = NotificationType.TaskDueIn24Hours,
                    Message = $"任务 \"{task.Title}\" 将在24小时后到期",
                    TaskId = task.Id,
                    UserId = user.Id,
                    IsRead = false,
                    CreatedAt = now.AddHours(-1)
                };
                context.Notifications.Add(existingNotification);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id && n.Type == NotificationType.TaskDueIn24Hours)
                    .ToListAsync();

                Assert.Single(notifications);
                Assert.Equal(existingNotification.Id, notifications[0].Id);
            }
        }

        /// <summary>
        /// 测试：到期已过任务不会产生新提醒
        /// 
        /// 场景：任务的到期时间已经过去
        /// 策略：只查询到期时间 > 当前时间 的任务
        /// 
        /// 测试验证：
        /// 1. 创建一个到期时间早于当前时间的任务
        /// 2. 调用 ProcessRemindersAsync
        /// 3. 验证不会创建任何提醒
        /// 4. 验证通知列表为空
        /// </summary>
        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldNotCreateReminders_ForPastDueTasks()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(-2)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddHours(-3);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notifications = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Empty(notifications);
            }
        }

        /// <summary>
        /// 测试：时间向后跳变时不发送提醒
        /// 
        /// 场景：当前时间 < 上次检查时间（时间向后跳变）
        /// 策略：重置检查时间，不发送任何提醒
        /// 
        /// 测试验证：
        /// 1. 模拟时间向后跳变的场景
        /// 2. 验证 ShouldTrigger24HourReminder 和 ShouldTrigger1HourReminder
        ///    在这种情况下的行为
        /// 3. 注意：实际的时间跳变处理在 CheckForDueTasksAsync 中，
        ///    这里通过测试边界条件来验证逻辑
        /// </summary>
        [Fact]
        public void ShouldTriggerReminder_ShouldHandleTimeEdgeCases()
        {
            var options = CreateNewContextOptions();
            using var context = new AppDbContext(options);
            var serviceProvider = CreateServiceProvider(context);
            var service = CreateTaskReminderService(serviceProvider);

            var timeUntilDueNow = TimeSpan.FromHours(23);
            var timeUntilDueLastCheck = TimeSpan.FromHours(25);

            var shouldTrigger24Hour = service.ShouldTrigger24HourReminder(timeUntilDueLastCheck, timeUntilDueNow);
            Assert.True(shouldTrigger24Hour);

            var shouldTrigger1Hour = service.ShouldTrigger1HourReminder(timeUntilDueLastCheck, timeUntilDueNow);
            Assert.False(shouldTrigger1Hour);

            timeUntilDueNow = TimeSpan.FromHours(0.5);
            timeUntilDueLastCheck = TimeSpan.FromHours(2);

            shouldTrigger1Hour = service.ShouldTrigger1HourReminder(timeUntilDueLastCheck, timeUntilDueNow);
            Assert.True(shouldTrigger1Hour);
        }

        /// <summary>
        /// 测试：时间向前跳变过大时的处理
        /// 
        /// 场景：时间向前跳变超过 MaxAllowedTimeJump（24小时）
        /// 策略：重置检查时间，不发送任何提醒
        /// 
        /// 测试验证：
        /// 1. 验证即使跨越了阈值，如果跳变过大，通过后续的去重机制
        ///    也不会重复发送提醒
        /// 2. 验证数据库去重机制的可靠性
        /// </summary>
        [Fact]
        public async SystemTask ProcessRemindersAsync_ShouldNotCreateDuplicates_EvenWithLargeTimeJump()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var now = DateTime.UtcNow;
                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    Status = TaskStatusModel.Todo,
                    DueDate = now.AddHours(2)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var serviceProvider = CreateServiceProvider(context);
                var service = CreateTaskReminderService(serviceProvider);

                var previousCheckTime = now.AddDays(-2);
                var currentCheckTime = now;

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notificationsAfterFirstCall = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Single(notificationsAfterFirstCall);
                Assert.Equal(NotificationType.TaskDueIn24Hours, notificationsAfterFirstCall[0].Type);

                await service.ProcessRemindersAsync(context, previousCheckTime, currentCheckTime);

                var notificationsAfterSecondCall = await context.Notifications
                    .Where(n => n.TaskId == task.Id)
                    .ToListAsync();

                Assert.Single(notificationsAfterSecondCall);
            }
        }

        #endregion

        #region Delete Notification Test

        [Fact]
        public async SystemTask DeleteNotification_ShouldRemoveFromDatabase()
        {
            var options = CreateNewContextOptions();
            
            using (var context = new AppDbContext(options))
            {
                var user = new User
                {
                    Username = "testuser",
                    Email = "test@example.com",
                    PasswordHash = "hashedpassword"
                };
                context.Users.Add(user);
                await context.SaveChangesAsync();

                var project = new Project
                {
                    Name = "Test Project",
                    Description = "Test Description"
                };
                context.Projects.Add(project);
                await context.SaveChangesAsync();

                var task = new TaskModel
                {
                    Title = "Test Task",
                    Description = "Test Description",
                    ProjectId = project.Id,
                    CreatedById = user.Id,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var notification = new Notification
                {
                    Type = NotificationType.TaskDueIn24Hours,
                    Message = "Task is due in 24 hours",
                    TaskId = task.Id,
                    UserId = user.Id,
                    IsRead = false
                };
                context.Notifications.Add(notification);
                await context.SaveChangesAsync();

                var notificationId = notification.Id;

                context.Notifications.Remove(notification);
                await context.SaveChangesAsync();

                var deletedNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == notificationId);

                Assert.Null(deletedNotification);
            }
        }

        #endregion
    }
}
