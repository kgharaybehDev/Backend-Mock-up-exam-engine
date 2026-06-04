namespace ProExam.Domain.Entities;

public class Expert
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? ExpertiseAreas { get; set; }
    public string? Qualifications { get; set; }
    public bool IsVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
