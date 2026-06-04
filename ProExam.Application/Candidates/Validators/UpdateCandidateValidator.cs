using FluentValidation;
using ProExam.Application.Candidates.DTOs;

namespace ProExam.Application.Candidates.Validators;

public class UpdateCandidateValidator : AbstractValidator<UpdateCandidateDto>
{
    public UpdateCandidateValidator()
    {
        When(x => x.Specialization is not null, () =>
            RuleFor(x => x.Specialization!).MaximumLength(100));

        When(x => x.CertificationTarget is not null, () =>
            RuleFor(x => x.CertificationTarget!).MaximumLength(150));

        When(x => x.Country is not null, () =>
            RuleFor(x => x.Country!).MaximumLength(100));
    }
}
