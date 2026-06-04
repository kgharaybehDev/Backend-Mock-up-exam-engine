using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset? ClickedAt { get; set; }
    public DateTimeOffset SentAt { get; set; }
}
