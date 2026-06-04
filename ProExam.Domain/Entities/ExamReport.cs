namespace ProExam.Domain.Entities;

public class ExamReport
{
    public Guid Id { get; set; }
    public Guid ExamAttemptId { get; set; }
    public Guid CandidateId { get; set; }
    public string? FlaggedQuestions { get; set; }
    public string? Recommendations { get; set; }
    public DateTimeOffset GeneratedAt { get; set; }
}
