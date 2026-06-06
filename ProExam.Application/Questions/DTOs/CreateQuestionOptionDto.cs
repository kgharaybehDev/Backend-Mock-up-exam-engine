namespace ProExam.Application.Questions.DTOs;

public class CreateQuestionOptionDto
{
    public string OptionLetter { get; set; } = string.Empty;
    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int DisplayOrder { get; set; }
}
