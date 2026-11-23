using FluentValidation;

namespace ConfHub.Application.Sessions.InviteSpeaker;

public sealed class InviteSpeakerCommandValidator : AbstractValidator<InviteSpeakerCommand>
{
    public InviteSpeakerCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .MaximumLength(256)
            .EmailAddress();
    }
}
