namespace ProExam.Domain.Entities;

public class CandidateAnswer
{
    public Guid Id { get; set; }
    public Guid AttemptQuestionId { get; set; }
    public string? AnswerText { get; set; }
    public bool IsCorrect { get; set; }
    public int TimeSpentSeconds { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
}
