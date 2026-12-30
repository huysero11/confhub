using ConfHub.Domain.Equipment;
using FluentValidation;

namespace ConfHub.Application.Equipment;

public static class EquipmentRules
{
    public static IRuleBuilderOptions<T, int> EquipmentQuantity<T>(this IRuleBuilder<T, int> ruleBuilder)
    {
        return ruleBuilder
            .InclusiveBetween(1, SessionEquipmentRequest.MaxQuantity)
            .WithErrorCode("EquipmentQuantityRange")
            .WithMessage("Quantity must be between 1 and 20.");
    }
}
