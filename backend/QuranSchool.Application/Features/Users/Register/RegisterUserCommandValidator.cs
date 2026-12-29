using FluentValidation;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Application.Features.Users.Register;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100).When(x => x.Role != UserRole.Student);
        RuleFor(x => x.Role).IsInEnum();
    }
}
