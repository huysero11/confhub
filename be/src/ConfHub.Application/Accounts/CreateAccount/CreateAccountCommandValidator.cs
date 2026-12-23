using ConfHub.Domain.Accounts;
using FluentValidation;

namespace ConfHub.Application.Accounts.CreateAccount;

public sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(command => command.FullName)
            .Must(fullName => fullName is not null && fullName.Trim().Length is >= 2 and <= 100)
            .WithErrorCode("FullNameLength")
            .WithMessage("Full name must be between 2 and 100 characters.");

        RuleFor(command => command.Email)
            .NotEmpty()
            .MaximumLength(256)
            .EmailAddress();

        // Ba vai trò còn lại tự đăng ký (BR05).
        RuleFor(command => command.Role)
            .Must(role => role is RoleCodes.Staff or RoleCodes.Admin)
            .WithErrorCode(AccountErrorCodes.RoleNotAllowed)
            .WithMessage("Only Staff or Admin accounts can be created here.");
    }
}
