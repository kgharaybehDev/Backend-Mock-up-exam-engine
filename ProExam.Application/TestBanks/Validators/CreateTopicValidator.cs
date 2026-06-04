using FluentValidation;
using ProExam.Application.TestBanks.DTOs;

namespace ProExam.Application.TestBanks.Validators;

public class CreateTopicValidator : AbstractValidator<CreateTopicDto>
{
    public CreateTopicValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
    }
}
