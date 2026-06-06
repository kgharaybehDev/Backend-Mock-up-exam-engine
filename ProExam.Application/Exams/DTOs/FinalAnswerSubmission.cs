namespace ProExam.Application.Exams.DTOs;

public class FinalAnswerSubmission
{
    public Guid AttemptQuestionId { get; set; }
    public string? AnswerText { get; set; }
    public int TimeSpentSeconds { get; set; }
}
