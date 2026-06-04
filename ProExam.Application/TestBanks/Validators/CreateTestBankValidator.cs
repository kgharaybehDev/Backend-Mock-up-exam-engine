using FluentValidation;
using ProExam.Application.TestBanks.DTOs;

namespace ProExam.Application.TestBanks.Validators;

public class CreateTestBankValidator : AbstractValidator<CreateTestBankDto>
{
    public CreateTestBankValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(100);
        RuleFor(x => x.CertificationType).NotEmpty().MaximumLength(100);
    }
}
