using FluentValidation;

namespace ConfHub.Application.Speakers.SetSpeakerAvailability;

public sealed class SetSpeakerAvailabilityCommandValidator : AbstractValidator<SetSpeakerAvailabilityCommand>
{
    public SetSpeakerAvailabilityCommandValidator()
    {
        RuleFor(command => command.Days).AvailabilityDays();

        RuleForEach(command => command.Days).NotNull().SetValidator(new DayAvailabilityInputValidator());
    }
}
