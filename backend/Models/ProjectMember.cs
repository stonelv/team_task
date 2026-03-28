namespace TeamTask.Api.Models
{
    public enum ProjectRole
    {
        Owner,
        Member
    }

    public class ProjectMember
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public int ProjectId { get; set; }
        public Project? Project { get; set; }
        public ProjectRole Role { get; set; } = ProjectRole.Member;
    }
}
