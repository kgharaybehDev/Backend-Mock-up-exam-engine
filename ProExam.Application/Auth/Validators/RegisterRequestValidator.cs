using FluentValidation;
using ProExam.Application.Auth.DTOs;

namespace ProExam.Application.Auth.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Password)
            .NotEmpty().MinimumLength(8)
            .Must(p => p.Any(char.IsUpper)).WithMessage("Password must contain at least one uppercase letter.")
            .Must(p => p.Any(char.IsDigit)).WithMessage("Password must contain at least one digit.")
            .Must(p => p.Any(c => !char.IsLetterOrDigit(c))).WithMessage("Password must contain at least one special character.");
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).Matches("^[a-zA-Z\\s-']+$").WithMessage("First name must contain only letters, spaces, hyphens, or apostrophes.");
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).Matches("^[a-zA-Z\\s-']+$").WithMessage("Last name must contain only letters, spaces, hyphens, or apostrophes.");
        RuleFor(x => x.Country).NotEmpty().MaximumLength(100);
    }
}
