namespace ProExam.Application.Exams.DTOs;

public class BulkAutosaveRequestDto
{
    public List<AnswerAutosaveItem> Answers { get; set; } = new();
}

public class AnswerAutosaveItem
{
    public Guid AttemptQuestionId { get; set; }
    public string? AnswerText { get; set; }
}
