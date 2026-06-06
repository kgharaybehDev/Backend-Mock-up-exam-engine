namespace ProExam.Application.Questions.DTOs;

public class CreateQuestionDto
{
    public Guid TopicId { get; set; }
    public string Body { get; set; } = string.Empty;
    public int DifficultyLevel { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<CreateQuestionOptionDto> Options { get; set; } = new();
    public List<QuestionAttachmentDto> Attachments { get; set; } = new();
}
