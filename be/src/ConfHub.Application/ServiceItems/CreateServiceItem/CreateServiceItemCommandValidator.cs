using ConfHub.Domain.ServiceItems;
using FluentValidation;

namespace ConfHub.Application.ServiceItems.CreateServiceItem;

public sealed class CreateServiceItemCommandValidator : AbstractValidator<CreateServiceItemCommand>
{
    public CreateServiceItemCommandValidator()
    {
        RuleFor(command => command.Kind)
            .Must(kind => Array.IndexOf(Enum.GetNames<ServiceItemKind>(), kind) >= 0)
            .WithErrorCode("InvalidKind")
            .WithMessage("Kind must be Consumable or Rental.");
        RuleFor(command => command.NameVi).ServiceItemName("NameViLength");
        RuleFor(command => command.NameEn).ServiceItemName("NameEnLength");
        RuleFor(command => command.UnitPrice).ServiceItemPrice();
        RuleFor(command => command.QuantityPerRoom).QuantityPerRoom();
        RuleFor(command => command.AvailableQuantity).AvailableQuantity();
        RuleFor(command => command.SupplierId).NotEmpty();
    }
}
