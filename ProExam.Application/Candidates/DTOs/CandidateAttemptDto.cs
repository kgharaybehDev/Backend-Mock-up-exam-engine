namespace ProExam.Application.Candidates.DTOs;

public class CandidateAttemptDto
{
    public Guid AttemptId { get; set; }
    public Guid ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public int? Score { get; set; }
    public bool? Passed { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public bool HasReport { get; set; }
}
