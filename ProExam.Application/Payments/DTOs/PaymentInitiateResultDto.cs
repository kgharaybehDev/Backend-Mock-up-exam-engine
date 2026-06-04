namespace ProExam.Application.Payments.DTOs;

public class PaymentInitiateResultDto
{
    public Guid PaymentId { get; set; }
    public Guid ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public decimal OriginalAmount { get; set; }
    public decimal DiscountApplied { get; set; }
    public decimal FinalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string? CouponCode { get; set; }
    public string? CheckoutUrl { get; set; }
    public string? HyperpayCheckoutId { get; set; }
    public string PaymentStatus { get; set; } = "Pending";
}
