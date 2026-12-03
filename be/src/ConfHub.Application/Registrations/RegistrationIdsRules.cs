using FluentValidation;

namespace ConfHub.Application.Registrations;

public static class RegistrationIdsRules
{
    public const int MaxPerBatch = 100;

    // BR57: duyệt / từ chối nhiều dòng, mỗi lần 1–100 dòng.
    public static IRuleBuilderOptions<T, List<Guid>> RegistrationIdBatch<T>(this IRuleBuilder<T, List<Guid>> ruleBuilder)
    {
        return ruleBuilder
            .Must(registrationIds => registrationIds is not null && registrationIds.Count >= 1 && registrationIds.Count <= MaxPerBatch)
            .WithErrorCode("RegistrationIdsRange")
            .WithMessage("Select between 1 and 100 registrations.");
    }
}
