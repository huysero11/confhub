using FluentValidation;

namespace ConfHub.Application.Equipment.UpdateEquipmentRequest;

public sealed class UpdateEquipmentRequestCommandValidator : AbstractValidator<UpdateEquipmentRequestCommand>
{
    public UpdateEquipmentRequestCommandValidator()
    {
        RuleFor(command => command.Quantity).EquipmentQuantity();
    }
}
