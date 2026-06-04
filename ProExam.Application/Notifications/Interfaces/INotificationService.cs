using ProExam.Application.Common.Models;
using ProExam.Application.Notifications.DTOs;

namespace ProExam.Application.Notifications.Interfaces;

public interface INotificationService
{
    Task<Result<int>> SendAsync(SendNotificationDto dto);
    Task<Result<PagedResult<NotificationDto>>> GetUserNotificationsAsync(Guid userId, bool? isRead, int page, int pageSize);
    Task<Result> MarkAsReadAsync(Guid notificationId, Guid userId);
    Task<Result<int>> MarkAllAsReadAsync(Guid userId);
}
