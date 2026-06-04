namespace ProExam.Application.Payments.DTOs;

public class PaymentWebhookDto
{
    public string HyperpayId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
}
