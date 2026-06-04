using ProExam.Application.Common.Models;
using ProExam.Application.Payments.DTOs;

namespace ProExam.Application.Payments.Interfaces;

public interface IPaymentService
{
    Task<Result<PaymentInitiateResultDto>> InitiateAsync(Guid userId, PaymentInitRequestDto dto);
    Task<Result> HandleWebhookAsync(WebhookRequestDto dto, string signatureHeader);
    Task<Result<PagedResult<PaymentDto>>> GetUserPaymentsAsync(Guid userId, int page, int pageSize);
    Task<Result<PaymentDto>> GetPaymentByIdAsync(Guid paymentId, Guid userId);
}
