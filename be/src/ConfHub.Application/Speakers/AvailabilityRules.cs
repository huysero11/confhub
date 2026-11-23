using FluentValidation;

namespace ConfHub.Application.Speakers;

// Rule FluentValidation dùng chung cho danh sách ngày của 2 lệnh lưu giờ rảnh (BTC và diễn giả).
public static class AvailabilityRules
{
    public static IRuleBuilderOptions<T, List<DayAvailabilityInput>> AvailabilityDays<T>(
        this IRuleBuilder<T, List<DayAvailabilityInput>> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty()
            .Must(HaveDistinctDays)
            .WithErrorCode("DuplicateDay")
            .WithMessage("Each day can appear only once.");
    }

    // Helper của AvailabilityDays (cùng lớp): Mỗi ngày chỉ được gửi một lần (danh sách null đã có lỗi NotEmpty).
    private static bool HaveDistinctDays(List<DayAvailabilityInput>? days)
    {
        if (days is null)
        {
            return true;
        }

        var dayIds = new HashSet<Guid>();
        foreach (var day in days)
        {
            if (!dayIds.Add(day.DayId))
            {
                return false;
            }
        }

        return true;
    }
}
