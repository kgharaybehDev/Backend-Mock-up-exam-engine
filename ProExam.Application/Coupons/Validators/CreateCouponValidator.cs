using FluentValidation;
using ProExam.Application.Coupons.DTOs;

namespace ProExam.Application.Coupons.Validators;

public class CreateCouponValidator : AbstractValidator<CreateCouponDto>
{
    public CreateCouponValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Length(6, 10).Matches("^[A-Za-z0-9]+$");
        RuleFor(x => x.DiscountValue).GreaterThan(0);
        RuleFor(x => x.MaxTotalUses).GreaterThan(0);
        RuleFor(x => x.MaxUsesPerCandidate).GreaterThan(0);
        RuleFor(x => x.ExpiresAt).GreaterThan(DateTimeOffset.UtcNow);
    }
}
