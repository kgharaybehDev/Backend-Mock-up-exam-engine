namespace ProExam.Application.Exams.DTOs;

public class ExamListItemDto
{
    public Guid ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Country { get; set; } = string.Empty;
    public string CertificationType { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int PassScore { get; set; }
    public string NavigationType { get; set; } = "Free";
    public decimal Price { get; set; }
    public string Currency { get; set; } = "QAR";
    public int TotalQuestions { get; set; }
    public bool IsPurchased { get; set; }
}
