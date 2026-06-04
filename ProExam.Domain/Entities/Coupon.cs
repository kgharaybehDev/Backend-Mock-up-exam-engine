using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class Coupon
{
    public Guid Id { get; set; }
    public Guid CreatedBy { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public int MaxTotalUses { get; set; }
    public int MaxUsesPerCandidate { get; set; } = 1;
    public int CurrentUsageCount { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
