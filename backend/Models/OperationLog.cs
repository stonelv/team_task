using System;

namespace TeamTask.Api.Models
{
    public enum OperationType
    {
        Create,
        Update,
        Delete,
        Assign,
        Comment,
        InviteMember,
        RemoveMember
    }

    public class OperationLog
    {
        public int Id { get; set; }
        public OperationType OperationType { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? EntityType { get; set; }
        public int? EntityId { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
