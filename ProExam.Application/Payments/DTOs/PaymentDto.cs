namespace ProExam.Application.Payments.DTOs;

public class PaymentDto
{
    public Guid PaymentId { get; set; }
    public Guid ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal DiscountApplied { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? CouponCode { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
}
