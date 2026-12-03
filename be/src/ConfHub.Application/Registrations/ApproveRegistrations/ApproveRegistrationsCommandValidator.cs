using FluentValidation;

namespace ConfHub.Application.Registrations.ApproveRegistrations;

public sealed class ApproveRegistrationsCommandValidator : AbstractValidator<ApproveRegistrationsCommand>
{
    public ApproveRegistrationsCommandValidator()
    {
        RuleFor(command => command.RegistrationIds).RegistrationIdBatch();
    }
}
