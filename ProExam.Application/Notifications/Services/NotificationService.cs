using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Notifications.DTOs;
using ProExam.Application.Notifications.Interfaces;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Notifications.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeService _dateTimeService;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IDateTimeService dateTimeService)
    {
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _dateTimeService = dateTimeService;
    }

    public async Task<Result<int>> SendAsync(SendNotificationDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Message))
            return Result.Failure<int>("Message is required.");

        int sentCount = 0;

        if (dto.TargetType == NotificationTargetType.User)
        {
            if (!dto.TargetId.HasValue)
                return Result.Failure<int>("Target ID is required when targeting a specific user.");

            var user = await _userRepository.GetByIdAsync(dto.TargetId.Value);
            if (user is null)
                return Result.Failure<int>("Target user not found.");

            await CreateNotificationAsync(dto.TargetId.Value, dto.Type, dto.Message);
            sentCount = 1;
        }
        else if (dto.TargetType == NotificationTargetType.All)
        {
            var candidates = await _userRepository.GetAllAsync();
            var candidateUsers = candidates.Where(u => u.RoleId == (int)UserRole.Candidate).ToList();

            foreach (var user in candidateUsers)
            {
                await CreateNotificationAsync(user.Id, dto.Type, dto.Message);
            }
            sentCount = candidateUsers.Count;
        }

        await _notificationRepository.SaveChangesAsync();
        return Result.Success(sentCount);
    }

    public async Task<Result<PagedResult<NotificationDto>>> GetUserNotificationsAsync(Guid userId, bool? isRead, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;

        var notifications = await _notificationRepository.GetByUserIdAsync(userId);
        var filtered = notifications.AsEnumerable();

        if (isRead.HasValue)
            filtered = filtered.Where(n => n.IsRead == isRead.Value);

        var list = filtered.OrderByDescending(n => n.SentAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var unreadCount = list.Count(n => !n.IsRead);

        var dtos = items.Select(n => new NotificationDto
        {
            Id = n.Id,
            Type = n.Type.ToString(),
            Message = n.Message,
            IsRead = n.IsRead,
            SentAt = n.SentAt,
            ReadAt = n.ReadAt
        }).ToList();

        return Result.Success(new PagedResult<NotificationDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            UnreadCount = unreadCount
        });
    }

    public async Task<Result> MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        var notification = await _notificationRepository.GetByIdAsync(notificationId);
        if (notification is null)
            return Result.Failure("Notification not found.");

        if (notification.UserId != userId)
            return Result.Failure("Notification not found.");

        notification.IsRead = true;
        notification.ReadAt = _dateTimeService.UtcNow;

        _notificationRepository.Update(notification);
        await _notificationRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<int>> MarkAllAsReadAsync(Guid userId)
    {
        var notifications = await _notificationRepository.GetByUserIdAsync(userId);
        var unread = notifications.Where(n => !n.IsRead).ToList();

        foreach (var notification in unread)
        {
            notification.IsRead = true;
            notification.ReadAt = _dateTimeService.UtcNow;
            _notificationRepository.Update(notification);
        }

        await _notificationRepository.SaveChangesAsync();

        return Result.Success(unread.Count);
    }

    private async Task CreateNotificationAsync(Guid userId, NotificationType type, string message)
    {
        var notification = new Domain.Entities.Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Message = message,
            IsRead = false,
            SentAt = _dateTimeService.UtcNow
        };

        await _notificationRepository.AddAsync(notification);
    }
}
