namespace ProExam.Application.Questions.DTOs;

public class QuestionDto
{
    public Guid Id { get; set; }
    public Guid TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int DifficultyLevel { get; set; }
    public bool IsActive { get; set; }
    public string? CorrectAnswer { get; set; }
    public string? Explanation { get; set; }
    public List<QuestionOptionDto> Options { get; set; } = new();
    public List<QuestionAttachmentDto> Attachments { get; set; } = new();
}
