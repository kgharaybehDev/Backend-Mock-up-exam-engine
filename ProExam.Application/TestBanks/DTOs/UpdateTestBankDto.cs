namespace ProExam.Application.TestBanks.DTOs;

public class UpdateTestBankDto
{
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string CertificationType { get; set; } = string.Empty;
    public string? Description { get; set; }
}
