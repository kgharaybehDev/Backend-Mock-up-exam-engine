namespace ProExam.Application.Auth.DTOs;

public class RegisterRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string? Specialization { get; set; }
    public string? CertificationTarget { get; set; }
    public string? Country { get; set; }
}
