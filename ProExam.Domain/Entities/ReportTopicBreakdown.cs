namespace ProExam.Domain.Entities;

public class ReportTopicBreakdown
{
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    public Guid TopicId { get; set; }
    public int CorrectCount { get; set; }
    public int IncorrectCount { get; set; }
    public decimal ScorePercent { get; set; }
    public int TimeSpentSeconds { get; set; }
}
