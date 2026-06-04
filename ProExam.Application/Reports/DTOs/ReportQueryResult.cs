namespace ProExam.Application.Reports.DTOs;

public class ReportQueryResult
{
    public ReportStatus Status { get; set; }
    public ExamReportDto? Report { get; set; }
    public int? EstimatedWaitSeconds { get; set; }
}

public enum ReportStatus
{
    Generating,
    Ready
}
