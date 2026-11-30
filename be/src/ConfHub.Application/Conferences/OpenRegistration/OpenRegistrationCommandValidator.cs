using FluentValidation;

namespace ConfHub.Application.Conferences.OpenRegistration;

public sealed class OpenRegistrationCommandValidator : AbstractValidator<OpenRegistrationCommand>
{
    public OpenRegistrationCommandValidator()
    {
        RuleFor(command => command.RegistrationCloseAt).NotEmpty();
    }
}
