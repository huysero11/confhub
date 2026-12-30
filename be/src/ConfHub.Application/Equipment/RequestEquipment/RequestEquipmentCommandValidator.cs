using FluentValidation;

namespace ConfHub.Application.Equipment.RequestEquipment;

public sealed class RequestEquipmentCommandValidator : AbstractValidator<RequestEquipmentCommand>
{
    public RequestEquipmentCommandValidator()
    {
        RuleFor(command => command.ServiceItemId).NotEmpty();
        RuleFor(command => command.Quantity).EquipmentQuantity();
    }
}
