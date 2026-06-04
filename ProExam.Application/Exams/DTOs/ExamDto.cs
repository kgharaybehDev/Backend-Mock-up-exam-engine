using ProExam.Domain.Enums;

namespace ProExam.Application.Exams.DTOs;

public class ExamDto
{
    public Guid Id { get; set; }
    public Guid TestBankId { get; set; }
    public string TestBankName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public int DurationMinutes { get; set; }
    public int PassScore { get; set; }
    public NavigationType NavigationType { get; set; }
    public ExamStatus Status { get; set; }
    public decimal Price { get; set; }
    public List<ExamCompositionDto> Compositions { get; set; } = new();
}
