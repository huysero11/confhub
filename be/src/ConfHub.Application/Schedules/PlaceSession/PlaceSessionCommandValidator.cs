using FluentValidation;

namespace ConfHub.Application.Schedules.PlaceSession;

public sealed class PlaceSessionCommandValidator : AbstractValidator<PlaceSessionCommand>
{
    public PlaceSessionCommandValidator()
    {
        RuleFor(command => command.DayId).NotEmpty();
        RuleFor(command => command.RoomId).NotEmpty();
    }
}
