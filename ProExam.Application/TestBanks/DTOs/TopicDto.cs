namespace ProExam.Application.TestBanks.DTOs;

public class TopicDto
{
    public Guid Id { get; set; }
    public Guid TestBankId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int TotalQuestions { get; set; }
    public bool IsActive { get; set; }
}
