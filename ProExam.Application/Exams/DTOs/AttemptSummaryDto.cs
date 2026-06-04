namespace ProExam.Application.Exams.DTOs;

public class AttemptSummaryDto
{
    public Guid AttemptId { get; set; }
    public Guid CandidateId { get; set; }
    public string? CandidateName { get; set; }
    public int? Score { get; set; }
    public bool? Passed { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
