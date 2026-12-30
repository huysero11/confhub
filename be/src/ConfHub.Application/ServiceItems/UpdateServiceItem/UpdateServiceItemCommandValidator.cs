using FluentValidation;

namespace ConfHub.Application.ServiceItems.UpdateServiceItem;

public sealed class UpdateServiceItemCommandValidator : AbstractValidator<UpdateServiceItemCommand>
{
    public UpdateServiceItemCommandValidator()
    {
        RuleFor(command => command.NameVi).ServiceItemName("NameViLength");
        RuleFor(command => command.NameEn).ServiceItemName("NameEnLength");
        RuleFor(command => command.UnitPrice).ServiceItemPrice();
        RuleFor(command => command.QuantityPerRoom).QuantityPerRoom();
        RuleFor(command => command.AvailableQuantity).AvailableQuantity();
        RuleFor(command => command.SupplierId).NotEmpty();
    }
}
