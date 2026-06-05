using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class Question
{
    public Guid Id { get; set; }
    public Guid TopicId { get; set; }
    public Guid ExpertId { get; set; }
    public string Body { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; } = QuestionType.MultipleChoice;
    public int DifficultyLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<QuestionAttachment> Attachments { get; set; } = new();
    public List<QuestionOption> Options { get; set; } = new();
    public DateTimeOffset CreatedAt { get; set; }
}
