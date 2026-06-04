using FluentValidation;
using ProExam.Application.Payments.DTOs;

namespace ProExam.Application.Payments.Validators;

public class InitiatePaymentValidator : AbstractValidator<PaymentInitRequestDto>
{
    public InitiatePaymentValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().Length(3);

        When(x => x.CouponCode is not null, () =>
            RuleFor(x => x.CouponCode!).MaximumLength(10));
    }
}
