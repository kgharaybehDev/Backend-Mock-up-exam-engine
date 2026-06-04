using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class ExamAttempt
{
    public Guid Id { get; set; }
    public Guid CandidateId { get; set; }
    public Guid ExamId { get; set; }
    public int? Score { get; set; }
    public bool? Passed { get; set; }
    public int? TotalTimeSeconds { get; set; }
    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
