namespace ProExam.Application.Admin.DTOs;

public class AdminCreateTopicDto
{
    public Guid TestBankId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
