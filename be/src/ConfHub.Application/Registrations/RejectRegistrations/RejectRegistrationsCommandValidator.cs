using FluentValidation;

namespace ConfHub.Application.Registrations.RejectRegistrations;

public sealed class RejectRegistrationsCommandValidator : AbstractValidator<RejectRegistrationsCommand>
{
    public RejectRegistrationsCommandValidator()
    {
        RuleFor(command => command.RegistrationIds).RegistrationIdBatch();
    }
}
