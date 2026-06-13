namespace ProExam.Application.Reports.DTOs;

public class ExamReportDto
{
    public Guid ReportId { get; set; }
    public Guid AttemptId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public int? Score { get; set; }
    public bool? Passed { get; set; }
    public int PassScore { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int? TotalTimeSeconds { get; set; }
    public int MinTimeSeconds { get; set; }
    public int MaxTimeSeconds { get; set; }
    public double AvgTimeSeconds { get; set; }
    public int TotalFlaggedCount { get; set; }
    public int AvgTimeCorrectAnswersSeconds { get; set; }
    public int AvgTimeIncorrectAnswersSeconds { get; set; }
    public List<TopicBreakdownDto> TopicBreakdowns { get; set; } = new();
    public List<DifficultyBreakdownDto> DifficultyBreakdowns { get; set; } = new();
    public List<FlaggedQuestionDto> FlaggedQuestions { get; set; } = new();
    public string? Recommendations { get; set; }
    public DateTimeOffset? GeneratedAt { get; set; }
}

public class DifficultyBreakdownDto
{
    public int Level { get; set; }
    public string LevelName { get; set; } = string.Empty;
    public int CorrectCount { get; set; }
    public int TotalQuestions { get; set; }
    public decimal ScorePercent { get; set; }
}

public class FlaggedQuestionDto
{
    public int OrderIndex { get; set; }
    public string QuestionBody { get; set; } = string.Empty;
    public string? YourAnswer { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
}

public class PerQuestionDetailDto
{
    public int OrderIndex { get; set; }
    public string QuestionBody { get; set; } = string.Empty;
    public List<global::ProExam.Application.Exams.DTOs.QuestionOptionDto> Options { get; set; } = new();
    public string? YourAnswer { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
    public int TimeSpentSeconds { get; set; }
    public bool IsFlagged { get; set; }
    public bool? IsCorrect { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public int DifficultyLevel { get; set; }
    public List<global::ProExam.Application.Exams.DTOs.AttemptAttachmentDto> Attachments { get; set; } = new();
}
