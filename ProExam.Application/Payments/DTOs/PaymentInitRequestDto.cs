namespace ProExam.Application.Payments.DTOs;

public class PaymentInitRequestDto
{
    public Guid ExamId { get; set; }
    public string? CouponCode { get; set; }
    public string Currency { get; set; } = "QAR";
}
