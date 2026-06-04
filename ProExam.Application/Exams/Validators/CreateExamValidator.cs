using FluentValidation;
using ProExam.Application.Exams.DTOs;

namespace ProExam.Application.Exams.Validators;

public class CreateExamValidator : AbstractValidator<CreateExamDto>
{
    public CreateExamValidator()
    {
        RuleFor(x => x.TestBankId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.DurationMinutes).GreaterThan(0);
        RuleFor(x => x.PassScore).InclusiveBetween(1, 100);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Compositions).NotEmpty();
        RuleForEach(x => x.Compositions).ChildRules(comp =>
        {
            comp.RuleFor(c => c.TopicId).NotEmpty();
            comp.RuleFor(c => c.QuestionCount).GreaterThan(0);
        });
    }
}
