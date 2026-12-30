using FluentValidation;

namespace ConfHub.Application.Equipment.ReviewEquipmentRequest;

public sealed class ReviewEquipmentRequestCommandValidator : AbstractValidator<ReviewEquipmentRequestCommand>
{
    public ReviewEquipmentRequestCommandValidator()
    {
        RuleFor(command => command.Quantity!.Value)
            .EquipmentQuantity()
            .When(command => command.Quantity.HasValue)
            .OverridePropertyName("Quantity");
    }
}
