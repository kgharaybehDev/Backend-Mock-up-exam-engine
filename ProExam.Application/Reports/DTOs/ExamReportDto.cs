namespace ProExam.Application.Reports.DTOs;

public class ExamReportDto
{
    public Guid ReportId { get; set; }
    public Guid AttemptId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public int? Score { get; set; }
    public bool? Passed { get; set; }
    public int PassScore { get; set; }
    public int? TotalTimeSeconds { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public List<TopicBreakdownDto> TopicBreakdowns { get; set; } = new();
    public List<FlaggedQuestionDto> FlaggedQuestions { get; set; } = new();
    public string? Recommendations { get; set; }
    public DateTimeOffset? GeneratedAt { get; set; }
}

public class FlaggedQuestionDto
{
    public int OrderIndex { get; set; }
    public string QuestionBody { get; set; } = string.Empty;
    public string? YourAnswer { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
}
