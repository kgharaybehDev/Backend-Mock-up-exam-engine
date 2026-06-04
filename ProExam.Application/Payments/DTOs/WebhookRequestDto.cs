namespace ProExam.Application.Payments.DTOs;

public class WebhookRequestDto
{
    public string Id { get; set; } = string.Empty;
    public HyperPayResultDto? Result { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string MerchantTransactionId { get; set; } = string.Empty;
}

public class HyperPayResultDto
{
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
