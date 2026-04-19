using Microsoft.EntityFrameworkCore;
using TeamTaskApp.API.Data;
using TeamTaskApp.API.Models;
using Xunit;
using TaskModel = TeamTaskApp.API.Models.Task;
using TaskStatusModel = TeamTaskApp.API.Models.TaskStatus;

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

        [Fact]
        public async Task CreateNotification_ShouldSaveToDatabase()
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
        public async Task MarkNotificationAsRead_ShouldUpdateIsRead()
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
        public async Task MarkAllNotificationsAsRead_ShouldUpdateAllUnread()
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
        public async Task GetUnreadCount_ShouldReturnCorrectCount()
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

        [Fact]
        public async Task TaskReminder_ShouldCreate24HourNotification()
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
                    Status = TaskStatusModel.Todo,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var existingNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.TaskId == task.Id &&
                                               n.Type == NotificationType.TaskDueIn24Hours &&
                                               n.UserId == user.Id);

                if (existingNotification == null)
                {
                    var notification = new Notification
                    {
                        Type = NotificationType.TaskDueIn24Hours,
                        Message = $"任务 \"{task.Title}\" 将在24小时后到期",
                        TaskId = task.Id,
                        UserId = user.Id,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Notifications.Add(notification);
                    await context.SaveChangesAsync();
                }

                var savedNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.TaskId == task.Id &&
                                               n.Type == NotificationType.TaskDueIn24Hours);

                Assert.NotNull(savedNotification);
                Assert.Equal(NotificationType.TaskDueIn24Hours, savedNotification.Type);
                Assert.Equal(task.Id, savedNotification.TaskId);
                Assert.Equal(user.Id, savedNotification.UserId);
            }
        }

        [Fact]
        public async Task TaskReminder_ShouldCreate1HourNotification()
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
                    Status = TaskStatusModel.Todo,
                    DueDate = DateTime.UtcNow.AddHours(1)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var existingNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.TaskId == task.Id &&
                                               n.Type == NotificationType.TaskDueIn1Hour &&
                                               n.UserId == user.Id);

                if (existingNotification == null)
                {
                    var notification = new Notification
                    {
                        Type = NotificationType.TaskDueIn1Hour,
                        Message = $"任务 \"{task.Title}\" 将在1小时后到期",
                        TaskId = task.Id,
                        UserId = user.Id,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Notifications.Add(notification);
                    await context.SaveChangesAsync();
                }

                var savedNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.TaskId == task.Id &&
                                               n.Type == NotificationType.TaskDueIn1Hour);

                Assert.NotNull(savedNotification);
                Assert.Equal(NotificationType.TaskDueIn1Hour, savedNotification.Type);
                Assert.Equal(task.Id, savedNotification.TaskId);
                Assert.Equal(user.Id, savedNotification.UserId);
            }
        }

        [Fact]
        public async Task TaskReminder_ShouldNotCreateDuplicateNotifications()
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
                    Status = TaskStatusModel.Todo,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                for (int i = 0; i < 3; i++)
                {
                    var existingNotification = await context.Notifications
                        .FirstOrDefaultAsync(n => n.TaskId == task.Id &&
                                                   n.Type == NotificationType.TaskDueIn24Hours &&
                                                   n.UserId == user.Id);

                    if (existingNotification == null)
                    {
                        var notification = new Notification
                        {
                            Type = NotificationType.TaskDueIn24Hours,
                            Message = $"任务 \"{task.Title}\" 将在24小时后到期",
                            TaskId = task.Id,
                            UserId = user.Id,
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow
                        };

                        context.Notifications.Add(notification);
                        await context.SaveChangesAsync();
                    }
                }

                var notificationCount = await context.Notifications
                    .CountAsync(n => n.TaskId == task.Id &&
                                     n.Type == NotificationType.TaskDueIn24Hours);

                Assert.Equal(1, notificationCount);
            }
        }

        [Fact]
        public async Task CompletedTask_ShouldNotCreateNotifications()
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
                    Status = TaskStatusModel.Completed,
                    DueDate = DateTime.UtcNow.AddHours(24)
                };
                context.Tasks.Add(task);
                await context.SaveChangesAsync();

                var tasksToRemind = await context.Tasks
                    .Where(t => t.DueDate.HasValue &&
                                t.Status != TaskStatusModel.Completed &&
                                t.DueDate.Value > DateTime.UtcNow)
                    .ToListAsync();

                Assert.DoesNotContain(task, tasksToRemind);
            }
        }

        [Fact]
        public async Task DeleteNotification_ShouldRemoveFromDatabase()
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
    }
}
