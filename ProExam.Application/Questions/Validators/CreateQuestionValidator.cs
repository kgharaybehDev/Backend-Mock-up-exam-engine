using FluentValidation;
using ProExam.Application.Questions.DTOs;

namespace ProExam.Application.Questions.Validators;

public class CreateQuestionValidator : AbstractValidator<CreateQuestionDto>
{
    public CreateQuestionValidator()
    {
        RuleFor(x => x.TopicId).NotEmpty();
        RuleFor(x => x.Body).NotEmpty();
        RuleFor(x => x.DifficultyLevel).InclusiveBetween(1, 3);

        RuleFor(x => x.Options)
            .NotEmpty().WithMessage("At least one option is required.");

        RuleForEach(x => x.Options)
            .ChildRules(opt =>
            {
                opt.RuleFor(o => o.OptionLetter).NotEmpty().WithMessage("Option letter is required.");
                opt.RuleFor(o => o.OptionText).NotEmpty().WithMessage("Option text is required.");
                opt.RuleFor(o => o.DisplayOrder).GreaterThanOrEqualTo(0);
            });

        RuleFor(x => x.Options)
            .Must(options => options.Count(o => o.IsCorrect) >= 1)
            .WithMessage("At least one option must be marked as correct.");

        RuleFor(x => x.Options)
            .Must(options => options.Select(o => o.OptionLetter.ToUpperInvariant()).Distinct().Count() == options.Count)
            .WithMessage("Duplicate option letters are not allowed.");
    }
}
