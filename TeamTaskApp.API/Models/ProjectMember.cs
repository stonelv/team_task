using System.ComponentModel.DataAnnotations;

namespace TeamTaskApp.API.Models
{
    public enum ProjectRole
    {
        Owner,
        Member
    }

    public class ProjectMember
    {
        [Key]
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public ProjectRole Role { get; set; } = ProjectRole.Member;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
