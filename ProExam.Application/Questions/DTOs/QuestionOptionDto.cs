namespace ProExam.Application.Questions.DTOs;

public class QuestionOptionDto
{
    public Guid Id { get; set; }
    public string OptionLetter { get; set; } = string.Empty;
    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int DisplayOrder { get; set; }
}
