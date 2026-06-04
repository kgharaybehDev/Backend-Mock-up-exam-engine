using ProExam.Domain.Enums;

namespace ProExam.Application.Notifications.DTOs;

public class SendNotificationDto
{
    public NotificationTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
}
