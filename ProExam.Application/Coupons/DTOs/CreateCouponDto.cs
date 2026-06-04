using ProExam.Domain.Enums;

namespace ProExam.Application.Coupons.DTOs;

public class CreateCouponDto
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public int MaxTotalUses { get; set; }
    public int MaxUsesPerCandidate { get; set; } = 1;
    public DateTimeOffset ExpiresAt { get; set; }
    public List<CouponApplicabilityItem> Applicability { get; set; } = new();
}

public class CouponApplicabilityItem
{
    public CouponTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }
}
