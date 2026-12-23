using FluentValidation;

namespace ConfHub.Application.Accounts.RejectAccount;

public sealed class RejectAccountCommandValidator : AbstractValidator<RejectAccountCommand>
{
    public RejectAccountCommandValidator()
    {
        RuleFor(command => command.Reason)
            .Must(reason => reason is not null && reason.Trim().Length is >= 1 and <= 500)
            .WithErrorCode("ReasonLength")
            .WithMessage("Reason must be between 1 and 500 characters.");
    }
}
