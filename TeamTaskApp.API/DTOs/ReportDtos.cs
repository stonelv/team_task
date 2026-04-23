namespace TeamTaskApp.API.DTOs
{
    public class ReportSummaryDto
    {
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int TodoTasks { get; set; }
        public double TotalEstimatedHours { get; set; }
        public double TotalActualHours { get; set; }
        public double CompletionRate { get; set; }
        public List<MemberReportDto> MemberReports { get; set; } = new List<MemberReportDto>();
    }

    public class MemberReportDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int TodoTasks { get; set; }
        public double EstimatedHours { get; set; }
        public double ActualHours { get; set; }
        public double CompletionRate { get; set; }
    }
}
