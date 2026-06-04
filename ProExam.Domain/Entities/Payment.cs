using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid CandidateId { get; set; }
    public Guid ExamId { get; set; }
    public Guid? CouponId { get; set; }
    public decimal Amount { get; set; }
    public decimal DiscountApplied { get; set; }
    public string Currency { get; set; } = "QAR";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? HyperpayId { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
