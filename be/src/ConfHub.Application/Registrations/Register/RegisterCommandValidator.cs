using FluentValidation;

namespace ConfHub.Application.Registrations.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(command => command.TicketTypeId).NotEmpty();
        RuleFor(command => command.DietType).DietTypeName();
        RuleFor(command => command.Allergies).AllergyNames();
        RuleFor(command => command.SessionIds).SessionIdList();
        RuleFor(command => command.OptionalBreakIds).BreakIdList();
    }
}
