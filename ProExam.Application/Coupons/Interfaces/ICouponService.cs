using ProExam.Application.Common.Models;
using ProExam.Application.Coupons.DTOs;

namespace ProExam.Application.Coupons.Interfaces;

public interface ICouponService
{
    Task<Result<PagedResult<CouponDto>>> GetAllAsync(bool? isExpired, string? targetType, int page, int pageSize);
    Task<Result<CouponDto>> GetByIdAsync(Guid couponId);
    Task<Result<CouponDto>> CreateAsync(CreateCouponDto dto, Guid adminUserId);
    Task<Result<CouponDto>> UpdateAsync(Guid couponId, CreateCouponDto dto);
    Task<Result> DeleteAsync(Guid couponId);
    Task<Result<CouponValidateResultDto>> ValidateCouponAsync(string code, Guid examId, Guid candidateId);
}
