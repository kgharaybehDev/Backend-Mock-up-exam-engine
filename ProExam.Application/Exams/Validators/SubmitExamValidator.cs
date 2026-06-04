using FluentValidation;
using ProExam.Application.Exams.DTOs;

namespace ProExam.Application.Exams.Validators;

public class SubmitExamValidator : AbstractValidator<SubmitExamDto>
{
    public SubmitExamValidator()
    {
        RuleFor(x => x.Answers).NotEmpty();
        RuleFor(x => x.TotalTimeSeconds).GreaterThanOrEqualTo(0);
        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(a => a.AttemptQuestionId).NotEmpty();
            answer.RuleFor(a => a.TimeSpentSeconds).GreaterThanOrEqualTo(0);
        });
    }
}
