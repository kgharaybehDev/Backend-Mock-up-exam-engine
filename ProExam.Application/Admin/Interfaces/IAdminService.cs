using ProExam.Application.Admin.DTOs;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;

namespace ProExam.Application.Admin.Interfaces;

public interface IAdminService
{
    Task<Result<PagedResult<UserManagementDto>>> GetUsersAsync(int? roleId, string? accountStatus, string? search, int page, int pageSize);
    Task<Result<UserManagementDto>> GetUserByIdAsync(Guid userId);
    Task<Result> UpdateUserStatusAsync(Guid userId, string newStatus, string? reason, Guid adminUserId);
    Task<Result<PagedResult<AttemptSummaryDto>>> GetUserAttemptsAsync(Guid userId, int page, int pageSize);
    Task<Result<PagedResult<AuditLogDto>>> GetAuditLogsAsync(Guid? userId, string? entityType, Guid? entityId, string? actionType, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize);
    Task<Result<AuditLogDto>> GetAuditLogByIdAsync(Guid logId);
}
