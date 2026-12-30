using ConfHub.Domain.ServiceItems;
using FluentValidation;

namespace ConfHub.Application.ServiceItems;

// Quy tắc nhập mặt hàng (BR90, BR92) dùng chung cho validator thêm và sửa.
public static class ServiceItemRules
{
    public static IRuleBuilderOptions<T, string> ServiceItemName<T>(this IRuleBuilder<T, string> ruleBuilder, string errorCode)
    {
        return ruleBuilder
            .Must(text => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= ServiceItem.MaxNameLength)
            .WithErrorCode(errorCode)
            .WithMessage("Name must satisfy the required length (maximum 100).");
    }

    public static IRuleBuilderOptions<T, decimal> ServiceItemPrice<T>(this IRuleBuilder<T, decimal> ruleBuilder)
    {
        return ruleBuilder
            .InclusiveBetween(0m, ServiceItem.MaxUnitPrice)
            .WithErrorCode("PriceRange")
            .WithMessage("Price must be between 0 and 100000000.")
            .Must(price => decimal.Truncate(price) == price)
            .WithErrorCode("PriceWhole")
            .WithMessage("Price must be a whole number of dong.");
    }

    // Bỏ trống được: hàng tiêu hao không có hai số này, hàng cho thuê coi như 0.
    public static IRuleBuilderOptions<T, int?> QuantityPerRoom<T>(this IRuleBuilder<T, int?> ruleBuilder)
    {
        return ruleBuilder
            .InclusiveBetween(0, ServiceItem.MaxQuantityPerRoom)
            .WithErrorCode("QuantityPerRoomRange")
            .WithMessage("Quantity per room must be between 0 and 50.");
    }

    public static IRuleBuilderOptions<T, int?> AvailableQuantity<T>(this IRuleBuilder<T, int?> ruleBuilder)
    {
        return ruleBuilder
            .InclusiveBetween(0, ServiceItem.MaxAvailableQuantity)
            .WithErrorCode("AvailableRange")
            .WithMessage("Available quantity must be between 0 and 1000.");
    }
}
