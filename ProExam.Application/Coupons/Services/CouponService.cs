using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Coupons.DTOs;
using ProExam.Application.Coupons.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Coupons.Services;

public class CouponService : ICouponService
{
    private readonly ICouponRepository _couponRepository;
    private readonly ICouponApplicabilityRepository _couponApplicabilityRepository;
    private readonly IExamRepository _examRepository;
    private readonly IDateTimeService _dateTimeService;

    public CouponService(
        ICouponRepository couponRepository,
        ICouponApplicabilityRepository couponApplicabilityRepository,
        IExamRepository examRepository,
        IDateTimeService dateTimeService)
    {
        _couponRepository = couponRepository;
        _couponApplicabilityRepository = couponApplicabilityRepository;
        _examRepository = examRepository;
        _dateTimeService = dateTimeService;
    }

    public async Task<Result<PagedResult<CouponDto>>> GetAllAsync(bool? isExpired, string? targetType, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;

        var coupons = await _couponRepository.GetAllAsync();
        var result = new List<CouponDto>();

        foreach (var c in coupons)
        {
            var expired = c.ExpiresAt < _dateTimeService.UtcNow;
            var exhausted = c.CurrentUsageCount >= c.MaxTotalUses;

            if (isExpired.HasValue && expired != isExpired.Value)
                continue;

            if (!string.IsNullOrWhiteSpace(targetType))
            {
                var applicability = await _couponApplicabilityRepository.GetByCouponIdAsync(c.Id);
                var matches = applicability.Any(a => a.TargetType.ToString().Equals(targetType, StringComparison.OrdinalIgnoreCase));
                if (!matches && !applicability.Any())
                    continue;
            }

            var app = await _couponApplicabilityRepository.GetByCouponIdAsync(c.Id);
            var remainingUses = Math.Max(0, c.MaxTotalUses - c.CurrentUsageCount);

            result.Add(new CouponDto
            {
                Id = c.Id,
                Code = c.Code,
                Description = c.Description,
                DiscountType = c.DiscountType,
                DiscountValue = c.DiscountValue,
                MaxTotalUses = c.MaxTotalUses,
                MaxUsesPerCandidate = c.MaxUsesPerCandidate,
                CurrentUsageCount = c.CurrentUsageCount,
                RemainingUses = remainingUses,
                ExpiresAt = c.ExpiresAt,
                IsExpired = expired,
                IsExhausted = exhausted,
                Applicability = app.Select(a => new CouponApplicabilityInfo
                {
                    TargetType = a.TargetType.ToString(),
                    TargetId = a.TargetId
                }).ToList(),
                CreatedAt = c.CreatedAt
            });
        }

        var totalCount = result.Count;
        var paged = result.OrderByDescending(r => r.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Result.Success(new PagedResult<CouponDto>
        {
            Items = paged,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<CouponDto>> GetByIdAsync(Guid couponId)
    {
        var c = await _couponRepository.GetByIdAsync(couponId);
        if (c is null)
            return Result.Failure<CouponDto>("Coupon not found.");

        var app = await _couponApplicabilityRepository.GetByCouponIdAsync(c.Id);
        var remainingUses = Math.Max(0, c.MaxTotalUses - c.CurrentUsageCount);

        return Result.Success(new CouponDto
        {
            Id = c.Id,
            Code = c.Code,
            Description = c.Description,
            DiscountType = c.DiscountType,
            DiscountValue = c.DiscountValue,
            MaxTotalUses = c.MaxTotalUses,
            MaxUsesPerCandidate = c.MaxUsesPerCandidate,
            CurrentUsageCount = c.CurrentUsageCount,
            RemainingUses = remainingUses,
            ExpiresAt = c.ExpiresAt,
            IsExpired = c.ExpiresAt < _dateTimeService.UtcNow,
            IsExhausted = c.CurrentUsageCount >= c.MaxTotalUses,
            Applicability = app.Select(a => new CouponApplicabilityInfo
            {
                TargetType = a.TargetType.ToString(),
                TargetId = a.TargetId
            }).ToList(),
            CreatedAt = c.CreatedAt
        });
    }

    public async Task<Result<CouponDto>> CreateAsync(CreateCouponDto dto, Guid adminUserId)
    {
        var code = dto.Code.ToUpperInvariant();
        var existing = await _couponRepository.GetByCodeAsync(code);
        if (existing is not null)
            return Result.Failure<CouponDto>("A coupon with this code already exists.");

        if (dto.DiscountType == DiscountType.Percentage && (dto.DiscountValue < 1 || dto.DiscountValue > 100))
            return Result.Failure<CouponDto>("Percentage discount must be between 1 and 100.");

        if (dto.MaxUsesPerCandidate > dto.MaxTotalUses)
            return Result.Failure<CouponDto>("Max uses per candidate cannot exceed total max uses.");

        var coupon = new Coupon
        {
            Id = Guid.NewGuid(),
            CreatedBy = adminUserId,
            Code = code,
            Description = dto.Description,
            DiscountType = dto.DiscountType,
            DiscountValue = dto.DiscountValue,
            MaxTotalUses = dto.MaxTotalUses,
            MaxUsesPerCandidate = dto.MaxUsesPerCandidate,
            CurrentUsageCount = 0,
            ExpiresAt = dto.ExpiresAt,
            CreatedAt = _dateTimeService.UtcNow
        };

        await _couponRepository.AddAsync(coupon);

        foreach (var app in dto.Applicability)
        {
            if (app.TargetType == CouponTargetType.Exam || app.TargetType == CouponTargetType.TestBank)
            {
                if (!app.TargetId.HasValue)
                    return Result.Failure<CouponDto>("Target ID is required for Exam and TestBank applicability.");
            }
            if (app.TargetType == CouponTargetType.SiteWide && app.TargetId.HasValue)
                return Result.Failure<CouponDto>("SiteWide applicability rules must not specify a target ID.");

            var applicability = new CouponApplicability
            {
                Id = Guid.NewGuid(),
                CouponId = coupon.Id,
                TargetType = app.TargetType,
                TargetId = app.TargetType == CouponTargetType.SiteWide ? null : app.TargetId
            };
            await _couponApplicabilityRepository.AddAsync(applicability);
        }

        await _couponRepository.SaveChangesAsync();

        return Result.Success(new CouponDto
        {
            Id = coupon.Id,
            Code = coupon.Code,
            Description = coupon.Description,
            DiscountType = coupon.DiscountType,
            DiscountValue = coupon.DiscountValue,
            MaxTotalUses = coupon.MaxTotalUses,
            MaxUsesPerCandidate = coupon.MaxUsesPerCandidate,
            CurrentUsageCount = coupon.CurrentUsageCount,
            RemainingUses = coupon.MaxTotalUses,
            ExpiresAt = coupon.ExpiresAt,
            IsExpired = false,
            IsExhausted = false,
            Applicability = dto.Applicability.Select(a => new CouponApplicabilityInfo
            {
                TargetType = a.TargetType.ToString(),
                TargetId = a.TargetType == CouponTargetType.SiteWide ? null : a.TargetId
            }).ToList(),
            CreatedAt = coupon.CreatedAt
        });
    }

    public async Task<Result<CouponDto>> UpdateAsync(Guid couponId, CreateCouponDto dto)
    {
        var coupon = await _couponRepository.GetByIdAsync(couponId);
        if (coupon is null)
            return Result.Failure<CouponDto>("Coupon not found.");

        if (dto.MaxTotalUses < coupon.CurrentUsageCount)
            return Result.Failure<CouponDto>($"Cannot reduce max uses below current usage count ({coupon.CurrentUsageCount}).");

        if (dto.DiscountType == DiscountType.Percentage && (dto.DiscountValue < 1 || dto.DiscountValue > 100))
            return Result.Failure<CouponDto>("Percentage discount must be between 1 and 100.");

        coupon.Description = dto.Description;
        coupon.DiscountType = dto.DiscountType;
        coupon.DiscountValue = dto.DiscountValue;
        coupon.MaxTotalUses = dto.MaxTotalUses;
        coupon.MaxUsesPerCandidate = dto.MaxUsesPerCandidate;
        coupon.ExpiresAt = dto.ExpiresAt;

        _couponRepository.Update(coupon);

        var existingApps = (await _couponApplicabilityRepository.GetByCouponIdAsync(couponId)).ToList();
        foreach (var app in existingApps)
            _couponApplicabilityRepository.Delete(app);
        await _couponApplicabilityRepository.SaveChangesAsync();

        foreach (var app in dto.Applicability)
        {
            var applicability = new CouponApplicability
            {
                Id = Guid.NewGuid(),
                CouponId = coupon.Id,
                TargetType = app.TargetType,
                TargetId = app.TargetType == CouponTargetType.SiteWide ? null : app.TargetId
            };
            await _couponApplicabilityRepository.AddAsync(applicability);
        }

        await _couponRepository.SaveChangesAsync();

        var newApps = await _couponApplicabilityRepository.GetByCouponIdAsync(couponId);
        var remainingUses = Math.Max(0, coupon.MaxTotalUses - coupon.CurrentUsageCount);

        return Result.Success(new CouponDto
        {
            Id = coupon.Id,
            Code = coupon.Code,
            Description = coupon.Description,
            DiscountType = coupon.DiscountType,
            DiscountValue = coupon.DiscountValue,
            MaxTotalUses = coupon.MaxTotalUses,
            MaxUsesPerCandidate = coupon.MaxUsesPerCandidate,
            CurrentUsageCount = coupon.CurrentUsageCount,
            RemainingUses = remainingUses,
            ExpiresAt = coupon.ExpiresAt,
            IsExpired = coupon.ExpiresAt < _dateTimeService.UtcNow,
            IsExhausted = coupon.CurrentUsageCount >= coupon.MaxTotalUses,
            Applicability = newApps.Select(a => new CouponApplicabilityInfo
            {
                TargetType = a.TargetType.ToString(),
                TargetId = a.TargetId
            }).ToList(),
            CreatedAt = coupon.CreatedAt
        });
    }

    public async Task<Result> DeleteAsync(Guid couponId)
    {
        var coupon = await _couponRepository.GetByIdAsync(couponId);
        if (coupon is null)
            return Result.Failure("Coupon not found.");

        if (coupon.CurrentUsageCount > 0)
            return Result.Failure("Cannot delete a coupon that has been used. Deactivate it by setting its expiry to the past instead.");

        var apps = await _couponApplicabilityRepository.GetByCouponIdAsync(couponId);
        foreach (var app in apps)
            _couponApplicabilityRepository.Delete(app);
        await _couponApplicabilityRepository.SaveChangesAsync();

        _couponRepository.Delete(coupon);
        await _couponRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<CouponValidateResultDto>> ValidateCouponAsync(string code, Guid examId, Guid candidateId)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Success(new CouponValidateResultDto { IsValid = false, Reason = "Exam not found." });

        var coupon = await _couponRepository.GetByCodeAsync(code.ToUpperInvariant());
        if (coupon is null)
            return Result.Success(new CouponValidateResultDto { IsValid = false, Reason = "Coupon not found." });

        if (coupon.ExpiresAt < _dateTimeService.UtcNow)
            return Result.Success(new CouponValidateResultDto { IsValid = false, Reason = "This coupon has expired." });

        if (coupon.CurrentUsageCount >= coupon.MaxTotalUses)
            return Result.Success(new CouponValidateResultDto { IsValid = false, Reason = "This coupon has reached its usage limit." });

        var applicability = await _couponApplicabilityRepository.GetByCouponIdAsync(coupon.Id);
        if (applicability.Any())
        {
            var applicable = applicability.Any(a =>
                a.TargetType == CouponTargetType.SiteWide ||
                (a.TargetType == CouponTargetType.TestBank && a.TargetId == exam.TestBankId) ||
                (a.TargetType == CouponTargetType.Exam && a.TargetId == exam.Id));

            if (!applicable)
                return Result.Success(new CouponValidateResultDto { IsValid = false, Reason = "This coupon is not valid for this exam." });
        }

        var discountAmount = coupon.DiscountType == DiscountType.Percentage
            ? exam.Price * coupon.DiscountValue / 100
            : coupon.DiscountValue;

        var finalPrice = Math.Max(0, exam.Price - discountAmount);

        return Result.Success(new CouponValidateResultDto
        {
            IsValid = true,
            CouponCode = coupon.Code,
            DiscountType = coupon.DiscountType.ToString(),
            DiscountValue = coupon.DiscountValue,
            OriginalPrice = exam.Price,
            DiscountAmount = discountAmount,
            FinalPrice = finalPrice,
            Currency = "QAR"
        });
    }
}
