using ConfHub.Application.Conferences;
using FluentValidation;

namespace ConfHub.Application.Speakers;

public sealed class TimeRangeInputValidator : AbstractValidator<TimeRangeInput>
{
    public TimeRangeInputValidator()
    {
        RuleFor(range => range.StartTime).QuarterHour();

        RuleFor(range => range.EndTime).QuarterHour().EndAfterStart(range => range.StartTime);
    }
}
