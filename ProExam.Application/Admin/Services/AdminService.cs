using ProExam.Application.Admin.DTOs;
using ProExam.Application.Admin.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Admin.Services;

public class AdminService : IAdminService
{
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IExamAttemptRepository _examAttemptRepository;
    private readonly IExamRepository _examRepository;

    public AdminService(
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository,
        IExamAttemptRepository examAttemptRepository,
        IExamRepository examRepository)
    {
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
        _examAttemptRepository = examAttemptRepository;
        _examRepository = examRepository;
    }

    public async Task<Result<PagedResult<UserManagementDto>>> GetUsersAsync(int? roleId, string? accountStatus, string? search, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;

        var users = await _userRepository.GetAllAsync();
        var filtered = users.AsEnumerable();

        if (roleId.HasValue)
            filtered = filtered.Where(u => u.RoleId == roleId.Value);

        if (!string.IsNullOrWhiteSpace(accountStatus) && Enum.TryParse<AccountStatus>(accountStatus, true, out var parsedStatus))
            filtered = filtered.Where(u => u.AccountStatus == parsedStatus);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLowerInvariant();
            filtered = filtered.Where(u =>
                u.Email.ToLowerInvariant().Contains(s) ||
                u.FirstName.ToLowerInvariant().Contains(s) ||
                u.LastName.ToLowerInvariant().Contains(s));
        }

        var list = filtered.OrderByDescending(u => u.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = items.Select(u => new UserManagementDto
        {
            UserId = u.Id,
            Email = u.Email,
            FirstName = u.FirstName,
            LastName = u.LastName,
            RoleId = u.RoleId,
            RoleName = u.RoleId switch
            {
                1 => "Admin",
                2 => "Expert",
                3 => "Candidate",
                _ => "Unknown"
            },
            AccountStatus = u.AccountStatus,
            LastLogin = u.LastLogin,
            CreatedAt = u.CreatedAt
        }).ToList();

        return Result.Success(new PagedResult<UserManagementDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<UserManagementDto>> GetUserByIdAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
            return Result.Failure<UserManagementDto>("User not found.");

        return Result.Success(new UserManagementDto
        {
            UserId = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            RoleId = user.RoleId,
            RoleName = user.RoleId switch
            {
                1 => "Admin",
                2 => "Expert",
                3 => "Candidate",
                _ => "Unknown"
            },
            AccountStatus = user.AccountStatus,
            LastLogin = user.LastLogin,
            CreatedAt = user.CreatedAt
        });
    }

    public async Task<Result> UpdateUserStatusAsync(Guid userId, string newStatus, string? reason, Guid adminUserId)
    {
        if (userId == adminUserId)
            return Result.Failure("Administrators cannot disable their own account.");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        if (!Enum.TryParse<AccountStatus>(newStatus, true, out var status))
            return Result.Failure("Invalid account status value.");

        user.AccountStatus = status;
        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<PagedResult<AttemptSummaryDto>>> GetUserAttemptsAsync(Guid userId, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;

        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null)
            return Result.Failure<PagedResult<AttemptSummaryDto>>("User not found.");

        var allAttempts = await _examAttemptRepository.GetByCandidateIdAsync(userId);
        var list = allAttempts.OrderByDescending(a => a.StartedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = new List<AttemptSummaryDto>();
        foreach (var item in items)
        {
            var exam = await _examRepository.GetByIdAsync(item.ExamId);
            dtos.Add(new AttemptSummaryDto
            {
                AttemptId = item.Id,
                CandidateId = item.CandidateId,
                CandidateName = $"{user.FirstName} {user.LastName}",
                Score = item.Score,
                Passed = item.Passed,
                Status = item.Status.ToString(),
                StartedAt = item.StartedAt,
                CompletedAt = item.CompletedAt
            });
        }

        return Result.Success(new PagedResult<AttemptSummaryDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<PagedResult<AuditLogDto>>> GetAuditLogsAsync(Guid? userId, string? entityType, Guid? entityId, string? actionType, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;

        var logs = await _auditLogRepository.GetAllAsync();
        var filtered = logs.AsEnumerable();

        if (userId.HasValue)
            filtered = filtered.Where(l => l.UserId == userId.Value);
        if (!string.IsNullOrWhiteSpace(entityType))
            filtered = filtered.Where(l => l.EntityType.Equals(entityType, StringComparison.OrdinalIgnoreCase));
        if (entityId.HasValue)
            filtered = filtered.Where(l => l.EntityId == entityId.Value);
        if (!string.IsNullOrWhiteSpace(actionType))
            filtered = filtered.Where(l => l.ActionType.Equals(actionType, StringComparison.OrdinalIgnoreCase));
        if (from.HasValue)
            filtered = filtered.Where(l => l.CreatedAt >= from.Value);
        if (to.HasValue)
            filtered = filtered.Where(l => l.CreatedAt <= to.Value);

        var list = filtered.OrderByDescending(l => l.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = new List<AuditLogDto>();
        foreach (var item in items)
        {
            var user = await _userRepository.GetByIdAsync(item.UserId);
            dtos.Add(new AuditLogDto
            {
                Id = item.Id,
                UserId = item.UserId,
                UserEmail = user?.Email ?? string.Empty,
                ActionType = item.ActionType,
                EntityType = item.EntityType,
                EntityId = item.EntityId,
                OldValues = item.OldValues,
                NewValues = item.NewValues,
                IpAddress = item.IpAddress,
                CreatedAt = item.CreatedAt
            });
        }

        return Result.Success(new PagedResult<AuditLogDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<AuditLogDto>> GetAuditLogByIdAsync(Guid logId)
    {
        var log = await _auditLogRepository.GetByIdAsync(logId);
        if (log is null)
            return Result.Failure<AuditLogDto>("Audit log entry not found.");

        var user = await _userRepository.GetByIdAsync(log.UserId);

        return Result.Success(new AuditLogDto
        {
            Id = log.Id,
            UserId = log.UserId,
            UserEmail = user?.Email ?? string.Empty,
            ActionType = log.ActionType,
            EntityType = log.EntityType,
            EntityId = log.EntityId,
            OldValues = log.OldValues,
            NewValues = log.NewValues,
            IpAddress = log.IpAddress,
            CreatedAt = log.CreatedAt
        });
    }
}
