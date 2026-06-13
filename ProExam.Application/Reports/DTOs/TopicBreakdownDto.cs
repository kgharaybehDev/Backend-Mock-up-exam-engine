namespace ProExam.Application.Reports.DTOs;

public class TopicBreakdownDto
{
    public string TopicName { get; set; } = string.Empty;
    public int CorrectCount { get; set; }
    public int IncorrectCount { get; set; }
    public decimal ScorePercent { get; set; }
    public int TimeSpentSeconds { get; set; }
    public int TotalQuestions { get; set; }
}
