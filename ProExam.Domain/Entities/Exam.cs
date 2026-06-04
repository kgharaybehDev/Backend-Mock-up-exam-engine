using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class Exam
{
    public Guid Id { get; set; }
    public Guid TestBankId { get; set; }
    public Guid ExpertId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public int DurationMinutes { get; set; }
    public int PassScore { get; set; }
    public NavigationType NavigationType { get; set; } = NavigationType.Free;
    public ExamStatus Status { get; set; } = ExamStatus.Draft;
    public decimal Price { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
