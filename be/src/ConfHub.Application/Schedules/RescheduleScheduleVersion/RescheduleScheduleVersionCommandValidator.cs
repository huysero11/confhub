using FluentValidation;

namespace ConfHub.Application.Schedules.RescheduleScheduleVersion;

public sealed class RescheduleScheduleVersionCommandValidator : AbstractValidator<RescheduleScheduleVersionCommand>
{
    public RescheduleScheduleVersionCommandValidator()
    {
        RuleFor(command => command.LockedSessionIds).NotNull();
    }
}
