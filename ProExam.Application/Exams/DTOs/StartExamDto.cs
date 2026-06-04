namespace ProExam.Application.Exams.DTOs;

public class StartExamDto
{
    public Guid AttemptId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public DateTimeOffset StartedAt { get; set; }
}
