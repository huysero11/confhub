using ConfHub.Domain.Speakers;
using FluentValidation;

namespace ConfHub.Application.Speakers;

public sealed class DayAvailabilityInputValidator : AbstractValidator<DayAvailabilityInput>
{
    public DayAvailabilityInputValidator()
    {
        RuleFor(day => day.Mode)
            .Must(IsKnownMode)
            .WithErrorCode("InvalidMode")
            .WithMessage("Mode must be AllDay, Unavailable or Ranges.");

        RuleFor(day => day.Ranges).NotNull();

        RuleFor(day => day.Ranges)
            .Must(ranges => ranges.Count > 0)
            .When(day => day.Mode == nameof(AvailabilityMode.Ranges) && day.Ranges is not null)
            .WithErrorCode("RangesRequired")
            .WithMessage("Ranges mode needs at least one range.");

        RuleFor(day => day.Ranges)
            .Must(ranges => ranges.Count == 0)
            .When(day => day.Mode != nameof(AvailabilityMode.Ranges) && day.Ranges is not null)
            .WithErrorCode("RangesNotAllowed")
            .WithMessage("Only Ranges mode can have ranges.");

        RuleForEach(day => day.Ranges)
            .NotNull()
            .SetValidator(new TimeRangeInputValidator());
    }

    private static bool IsKnownMode(string? mode)
    {
        return mode is nameof(AvailabilityMode.AllDay)
            or nameof(AvailabilityMode.Unavailable)
            or nameof(AvailabilityMode.Ranges);
    }
}
