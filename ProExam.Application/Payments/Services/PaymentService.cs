using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Payments.DTOs;
using ProExam.Application.Payments.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Payments.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly ICouponApplicabilityRepository _couponApplicabilityRepository;
    private readonly IExamRepository _examRepository;
    private readonly ITestBankRepository _testBankRepository;
    private readonly IDateTimeService _dateTimeService;

    public PaymentService(
        IPaymentRepository paymentRepository,
        ICouponRepository couponRepository,
        ICouponApplicabilityRepository couponApplicabilityRepository,
        IExamRepository examRepository,
        ITestBankRepository testBankRepository,
        IDateTimeService dateTimeService)
    {
        _paymentRepository = paymentRepository;
        _couponRepository = couponRepository;
        _couponApplicabilityRepository = couponApplicabilityRepository;
        _examRepository = examRepository;
        _testBankRepository = testBankRepository;
        _dateTimeService = dateTimeService;
    }

    public async Task<Result<PaymentInitiateResultDto>> InitiateAsync(Guid userId, PaymentInitRequestDto dto)
    {
        var exam = await _examRepository.GetByIdAsync(dto.ExamId);
        if (exam is null)
            return Result.Failure<PaymentInitiateResultDto>("Exam not found or is not available for purchase.");

        if (exam.Status != ExamStatus.Published)
            return Result.Failure<PaymentInitiateResultDto>("Exam is not available for purchase.");

        Coupon? coupon = null;
        if (!string.IsNullOrEmpty(dto.CouponCode))
        {
            coupon = await _couponRepository.GetByCodeAsync(dto.CouponCode.ToUpperInvariant());
            if (coupon is null)
                return Result.Failure<PaymentInitiateResultDto>("Coupon code not found.");

            if (coupon.ExpiresAt < _dateTimeService.UtcNow)
                return Result.Failure<PaymentInitiateResultDto>("This coupon has expired.");

            if (coupon.CurrentUsageCount >= coupon.MaxTotalUses)
                return Result.Failure<PaymentInitiateResultDto>("This coupon has reached its maximum number of uses.");

            var applicability = await _couponApplicabilityRepository.GetByCouponIdAsync(coupon.Id);
            if (applicability.Any())
            {
                var applicable = applicability.Any(a =>
                    a.TargetType == CouponTargetType.SiteWide ||
                    (a.TargetType == CouponTargetType.TestBank && a.TargetId == exam.TestBankId) ||
                    (a.TargetType == CouponTargetType.Exam && a.TargetId == exam.Id));

                if (!applicable)
                    return Result.Failure<PaymentInitiateResultDto>("This coupon is not applicable to this exam.");
            }
        }

        var discountAmount = 0m;
        if (coupon is not null)
        {
            discountAmount = coupon.DiscountType == DiscountType.Percentage
                ? exam.Price * coupon.DiscountValue / 100
                : coupon.DiscountValue;
        }

        var finalAmount = Math.Max(0, exam.Price - discountAmount);

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            CandidateId = userId,
            ExamId = dto.ExamId,
            CouponId = coupon?.Id,
            Amount = finalAmount,
            DiscountApplied = discountAmount,
            Currency = dto.Currency,
            Status = PaymentStatus.Pending,
            CreatedAt = _dateTimeService.UtcNow
        };

        await _paymentRepository.AddAsync(payment);
        await _paymentRepository.SaveChangesAsync();

        return Result.Success(new PaymentInitiateResultDto
        {
            PaymentId = payment.Id,
            ExamId = exam.Id,
            ExamTitle = exam.Title,
            OriginalAmount = exam.Price,
            DiscountApplied = discountAmount,
            FinalAmount = finalAmount,
            Currency = dto.Currency,
            CouponCode = coupon?.Code,
            PaymentStatus = "Pending"
        });
    }

    public async Task<Result> HandleWebhookAsync(WebhookRequestDto dto, string signatureHeader)
    {
        if (!Guid.TryParse(dto.MerchantTransactionId, out var paymentId))
            return Result.Success();

        var payment = await _paymentRepository.GetByIdAsync(paymentId);
        if (payment is null)
            return Result.Success();

        if (payment.Status == PaymentStatus.Completed && payment.HyperpayId == dto.Id)
            return Result.Success();

        var isSuccess = dto.Result?.Code.StartsWith("000", StringComparison.Ordinal) == true;

        if (isSuccess)
        {
            payment.Status = PaymentStatus.Completed;
            payment.HyperpayId = dto.Id;
            payment.PaidAt = _dateTimeService.UtcNow;

            _paymentRepository.Update(payment);
            await _paymentRepository.SaveChangesAsync();

            if (payment.CouponId.HasValue)
            {
                var rowsAffected = await _couponRepository.IncrementUsageAtomicAsync(payment.CouponId.Value);
                if (rowsAffected == 0)
                {
                    payment.Status = PaymentStatus.Failed;
                    _paymentRepository.Update(payment);
                    await _paymentRepository.SaveChangesAsync();
                    return Result.Success();
                }
            }
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.HyperpayId = dto.Id;
            _paymentRepository.Update(payment);
            await _paymentRepository.SaveChangesAsync();
        }

        return Result.Success();
    }

    public async Task<Result<PagedResult<PaymentDto>>> GetUserPaymentsAsync(Guid userId, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;

        var payments = await _paymentRepository.GetByCandidateIdAsync(userId);
        var list = payments.OrderByDescending(p => p.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = new List<PaymentDto>();
        foreach (var item in items)
        {
            var exam = await _examRepository.GetByIdAsync(item.ExamId);
            Coupon? coupon = item.CouponId.HasValue ? await _couponRepository.GetByIdAsync(item.CouponId.Value) : null;

            dtos.Add(new PaymentDto
            {
                PaymentId = item.Id,
                ExamId = item.ExamId,
                ExamTitle = exam?.Title ?? string.Empty,
                Amount = item.Amount,
                DiscountApplied = item.DiscountApplied,
                Currency = item.Currency,
                Status = item.Status.ToString(),
                CouponCode = coupon?.Code,
                PaidAt = item.PaidAt
            });
        }

        return Result.Success(new PagedResult<PaymentDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<PaymentDto>> GetPaymentByIdAsync(Guid paymentId, Guid userId)
    {
        var payment = await _paymentRepository.GetByIdAsync(paymentId);
        if (payment is null)
            return Result.Failure<PaymentDto>("Payment not found.");

        if (payment.CandidateId != userId)
            return Result.Failure<PaymentDto>("Payment not found.");

        var exam = await _examRepository.GetByIdAsync(payment.ExamId);
        Coupon? coupon = payment.CouponId.HasValue ? await _couponRepository.GetByIdAsync(payment.CouponId.Value) : null;

        return Result.Success(new PaymentDto
        {
            PaymentId = payment.Id,
            ExamId = payment.ExamId,
            ExamTitle = exam?.Title ?? string.Empty,
            Amount = payment.Amount,
            DiscountApplied = payment.DiscountApplied,
            Currency = payment.Currency,
            Status = payment.Status.ToString(),
            CouponCode = coupon?.Code,
            PaidAt = payment.PaidAt
        });
    }
}
