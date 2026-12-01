using FluentValidation;

namespace ConfHub.Application.TicketTypes.CreateTicketType;

public sealed class CreateTicketTypeCommandValidator : AbstractValidator<CreateTicketTypeCommand>
{
    public CreateTicketTypeCommandValidator()
    {
        RuleFor(command => command.NameVi).TicketTypeName("NameViLength");
        RuleFor(command => command.NameEn).TicketTypeName("NameEnLength");
        RuleFor(command => command.Price).TicketTypePrice();
        RuleFor(command => command.Quota).TicketTypeQuota();
    }
}
