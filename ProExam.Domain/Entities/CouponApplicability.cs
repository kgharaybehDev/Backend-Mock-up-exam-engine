using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class CouponApplicability
{
    public Guid Id { get; set; }
    public Guid CouponId { get; set; }
    public CouponTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }
}
