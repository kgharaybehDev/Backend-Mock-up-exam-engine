using ProExam.Domain.Enums;

namespace ProExam.Application.Exams.DTOs;

public class CreateExamDto
{
    public Guid TestBankId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public int DurationMinutes { get; set; }
    public int PassScore { get; set; }
    public NavigationType NavigationType { get; set; } = NavigationType.Free;
    public decimal Price { get; set; }
    public List<CreateExamCompositionItem> Compositions { get; set; } = new();
}

public class CreateExamCompositionItem
{
    public Guid TopicId { get; set; }
    public int QuestionCount { get; set; }
}
