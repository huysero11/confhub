using FluentValidation;

namespace ConfHub.Application.Equipment.AddSessionEquipment;

public sealed class AddSessionEquipmentCommandValidator : AbstractValidator<AddSessionEquipmentCommand>
{
    public AddSessionEquipmentCommandValidator()
    {
        RuleFor(command => command.SessionId).NotEmpty();
        RuleFor(command => command.ServiceItemId).NotEmpty();
        RuleFor(command => command.Quantity).EquipmentQuantity();
    }
}
