using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public int RoleId { get; set; }
    public DateTimeOffset? LastLogin { get; set; }
    public DateTimeOffset? LastLogout { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
