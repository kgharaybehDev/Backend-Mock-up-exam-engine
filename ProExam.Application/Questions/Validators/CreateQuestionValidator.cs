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
        RuleFor(x => x.CorrectAnswer).NotEmpty();
    }
}
