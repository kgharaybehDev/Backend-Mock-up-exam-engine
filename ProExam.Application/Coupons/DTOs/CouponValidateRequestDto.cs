namespace ProExam.Application.Coupons.DTOs;

public class CouponValidateRequestDto
{
    public string CouponCode { get; set; } = string.Empty;
    public Guid ExamId { get; set; }
}
