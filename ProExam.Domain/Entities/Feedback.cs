namespace ProExam.Domain.Entities;

public class Feedback
{
    public Guid Id { get; set; }
    public Guid ExpertId { get; set; }
    public Guid QuestionId { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
