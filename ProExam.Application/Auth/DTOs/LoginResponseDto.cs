namespace ProExam.Application.Auth.DTOs;

public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
    public string TokenType { get; set; } = "Bearer";
    public LoginUserDto User { get; set; } = new();
}

public class LoginUserDto
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class RegisterResponseDto
{
    public Guid UserId { get; set; }
    public Guid CandidateId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string Role { get; set; } = "Candidate";
}

public class RegisterExpertResponseDto
{
    public Guid UserId { get; set; }
    public Guid ExpertId { get; set; }
    public string Email { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
}

public class RefreshTokenResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}
