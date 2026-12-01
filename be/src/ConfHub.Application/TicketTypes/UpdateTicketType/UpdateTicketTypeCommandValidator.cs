using FluentValidation;

namespace ConfHub.Application.TicketTypes.UpdateTicketType;

public sealed class UpdateTicketTypeCommandValidator : AbstractValidator<UpdateTicketTypeCommand>
{
    public UpdateTicketTypeCommandValidator()
    {
        RuleFor(command => command.NameVi).TicketTypeName("NameViLength");
        RuleFor(command => command.NameEn).TicketTypeName("NameEnLength");
        RuleFor(command => command.Price).TicketTypePrice();
        RuleFor(command => command.Quota).TicketTypeQuota();
    }
}
