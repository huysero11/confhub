using ConfHub.Application.Speakers;
using FluentValidation;

namespace ConfHub.Application.Speaking.SetMyAvailability;

public sealed class SetMyAvailabilityCommandValidator : AbstractValidator<SetMyAvailabilityCommand>
{
    public SetMyAvailabilityCommandValidator()
    {
        RuleFor(command => command.Days).AvailabilityDays();

        RuleForEach(command => command.Days).NotNull().SetValidator(new DayAvailabilityInputValidator());
    }
}
