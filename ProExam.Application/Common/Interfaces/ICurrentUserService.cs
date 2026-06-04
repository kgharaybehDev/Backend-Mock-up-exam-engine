namespace ProExam.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    int? RoleId { get; }
    bool IsAuthenticated { get; }
}
