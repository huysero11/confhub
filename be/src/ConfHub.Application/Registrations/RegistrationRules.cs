using ConfHub.Domain.Registrations;
using FluentValidation;

namespace ConfHub.Application.Registrations;

// Rule FluentValidation dùng chung cho các lệnh có chế độ ăn, dị ứng, danh sách phiên.
public static class RegistrationRules
{
    public static IRuleBuilderOptions<T, string> DietTypeName<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .Must(RegistrationInputs.IsDietType)
            .WithErrorCode("InvalidDiet")
            .WithMessage("Diet type must be Regular or Vegetarian.");
    }

    public static IRuleBuilderOptions<T, List<string>> AllergyNames<T>(this IRuleBuilder<T, List<string>> ruleBuilder)
    {
        return ruleBuilder
            .NotNull()
            .Must(names => names is null || names.TrueForAll(RegistrationInputs.IsAllergy))
            .WithErrorCode("InvalidAllergy")
            .WithMessage("Allergies must be Seafood, Peanut, Dairy or Gluten.");
    }

    public static IRuleBuilderOptions<T, List<Guid>> SessionIdList<T>(this IRuleBuilder<T, List<Guid>> ruleBuilder)
    {
        return ruleBuilder
            .NotNull()
            .Must(sessionIds => sessionIds is null || sessionIds.Count <= Registration.MaxInterests)
            .WithErrorCode("SessionIdsRange")
            .WithMessage("At most 100 sessions can be selected.");
    }

    public static IRuleBuilderOptions<T, List<Guid>> BreakIdList<T>(this IRuleBuilder<T, List<Guid>> ruleBuilder)
    {
        return ruleBuilder
            .NotNull()
            .Must(breakIds => breakIds is null || breakIds.Count <= Registration.MaxOptionalMeals)
            .WithErrorCode("BreakIdsRange")
            .WithMessage("At most 100 meals can be selected.");
    }
}
