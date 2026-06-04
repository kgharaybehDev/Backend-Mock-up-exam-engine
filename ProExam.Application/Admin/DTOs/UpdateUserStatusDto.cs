namespace ProExam.Application.Admin.DTOs;

public class UpdateUserStatusDto
{
    public string AccountStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
}
