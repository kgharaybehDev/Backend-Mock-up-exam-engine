namespace ProExam.Application.Exams.DTOs;

public class AttemptSubmitResultDto
{
    public Guid AttemptId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int? Score { get; set; }
    public bool? Passed { get; set; }
    public int? TotalTimeSeconds { get; set; }
    public string ReportStatus { get; set; } = "generating";
    public string ReportUrl { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
