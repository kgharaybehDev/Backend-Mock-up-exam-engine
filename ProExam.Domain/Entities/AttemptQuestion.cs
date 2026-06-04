namespace ProExam.Domain.Entities;

public class AttemptQuestion
{
    public Guid Id { get; set; }
    public Guid ExamAttemptId { get; set; }
    public Guid QuestionId { get; set; }
    public Guid? CandidateAnswerId { get; set; }
    public int OrderIndex { get; set; }
    public int TimeSpentSeconds { get; set; }
    public bool? IsCorrect { get; set; }
    public bool IsFlagged { get; set; }
}
