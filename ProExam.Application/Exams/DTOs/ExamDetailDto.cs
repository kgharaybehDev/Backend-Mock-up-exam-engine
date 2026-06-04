namespace ProExam.Application.Exams.DTOs;

public class ExamDetailDto
{
    public Guid ExamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public int DurationMinutes { get; set; }
    public int PassScore { get; set; }
    public string NavigationType { get; set; } = "Free";
    public decimal Price { get; set; }
    public string Currency { get; set; } = "QAR";
    public List<ExamCompositionInfo> Composition { get; set; } = new();
    public bool IsPurchased { get; set; }
    public int CandidateAttempts { get; set; }
}

public class ExamCompositionInfo
{
    public string TopicName { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
}
