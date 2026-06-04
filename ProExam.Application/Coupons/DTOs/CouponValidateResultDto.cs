namespace ProExam.Application.Coupons.DTOs;

public class CouponValidateResultDto
{
    public bool IsValid { get; set; }
    public string? Reason { get; set; }
    public string? CouponCode { get; set; }
    public string? DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalPrice { get; set; }
    public string Currency { get; set; } = "QAR";
}
