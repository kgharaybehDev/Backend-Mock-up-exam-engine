namespace ProExam.Application.Exams.DTOs;

public class SubmitExamDto
{
    public List<QuestionAnswerSubmission> Answers { get; set; } = new();
    public int TotalTimeSeconds { get; set; }
}

public class QuestionAnswerSubmission
{
    public Guid AttemptQuestionId { get; set; }
    public string? AnswerText { get; set; }
    public bool IsFlagged { get; set; }
    public int TimeSpentSeconds { get; set; }
}
