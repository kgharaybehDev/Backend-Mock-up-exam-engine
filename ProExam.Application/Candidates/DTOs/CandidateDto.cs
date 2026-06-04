namespace ProExam.Application.Candidates.DTOs;

public class CandidateDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public string? CertificationTarget { get; set; }
    public string Country { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
