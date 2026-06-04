using ProExam.Domain.Enums;

namespace ProExam.Application.Coupons.DTOs;

public class CouponDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public int MaxTotalUses { get; set; }
    public int MaxUsesPerCandidate { get; set; }
    public int CurrentUsageCount { get; set; }
    public int RemainingUses { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public bool IsExpired { get; set; }
    public bool IsExhausted { get; set; }
    public List<CouponApplicabilityInfo> Applicability { get; set; } = new();
    public DateTimeOffset CreatedAt { get; set; }
}

public class CouponApplicabilityInfo
{
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
}
