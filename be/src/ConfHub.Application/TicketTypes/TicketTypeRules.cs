using ConfHub.Domain.Registrations;
using FluentValidation;

namespace ConfHub.Application.TicketTypes;

// Quy tắc nhập loại vé (BR43) dùng chung cho validator thêm và sửa.
public static class TicketTypeRules
{
    public static IRuleBuilderOptions<T, string> TicketTypeName<T>(this IRuleBuilder<T, string> ruleBuilder, string errorCode)
    {
        return ruleBuilder
            .Must(text => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= TicketType.MaxNameLength)
            .WithErrorCode(errorCode)
            .WithMessage("Name must satisfy the required length (maximum 100).");
    }

    public static IRuleBuilderOptions<T, decimal> TicketTypePrice<T>(this IRuleBuilder<T, decimal> ruleBuilder)
    {
        return ruleBuilder
            .InclusiveBetween(0m, TicketType.MaxPrice)
            .WithErrorCode("PriceRange")
            .WithMessage("Price must be between 0 and 100000000.")
            .Must(price => decimal.Truncate(price) == price)
            .WithErrorCode("PriceWhole")
            .WithMessage("Price must be a whole number of dong.");
    }

    public static IRuleBuilderOptions<T, int> TicketTypeQuota<T>(this IRuleBuilder<T, int> ruleBuilder)
    {
        return ruleBuilder
            .InclusiveBetween(1, TicketType.MaxQuota)
            .WithErrorCode("QuotaRange")
            .WithMessage("Quota must be between 1 and 10000.");
    }
}
