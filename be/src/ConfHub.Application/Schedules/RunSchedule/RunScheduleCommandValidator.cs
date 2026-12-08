using FluentValidation;

namespace ConfHub.Application.Schedules.RunSchedule;

public sealed class RunScheduleCommandValidator : AbstractValidator<RunScheduleCommand>
{
    // Cùng sai số với ObjectiveWeights của thư viện: qua được đây thì job không bị lỗi tổng trọng số.
    private const double SumTolerance = 1e-6;

    public RunScheduleCommandValidator()
    {
        RuleFor(command => command.Method)
            .Must(ScheduleRunMethods.IsRunnable)
            .When(command => command.Method is not null)
            .WithErrorCode("ScheduleMethod");

        When(command => command.Weights is not null, () =>
        {
            RuleFor(command => command.Weights!.Conflict).InclusiveBetween(0, 1).WithErrorCode("WeightRange");
            RuleFor(command => command.Weights!.Load).InclusiveBetween(0, 1).WithErrorCode("WeightRange");
            RuleFor(command => command.Weights!.Waste).InclusiveBetween(0, 1).WithErrorCode("WeightRange");
            RuleFor(command => command.Weights)
                .Must(weights => Math.Abs(weights!.Conflict + weights.Load + weights.Waste - 1) <= SumTolerance)
                .WithErrorCode("WeightSum");
        });
    }
}
