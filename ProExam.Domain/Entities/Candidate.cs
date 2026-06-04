namespace ProExam.Domain.Entities;

public class Candidate
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? Specialization { get; set; }
    public string? CertificationTarget { get; set; }
    public string Country { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
