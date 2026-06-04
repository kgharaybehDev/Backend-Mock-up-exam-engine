using FluentValidation;
using ProExam.Application.Questions.DTOs;

namespace ProExam.Application.Questions.Validators;

public class CreateAttachmentValidator : AbstractValidator<CreateAttachmentDto>
{
    public CreateAttachmentValidator()
    {
        RuleFor(x => x.FilePathUrl).NotEmpty().MaximumLength(500);
        RuleFor(x => x.FileType).IsInEnum();
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}
