namespace ProExam.Domain.Entities;

public class QuestionAnswer
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public Guid ExpertId { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
}
