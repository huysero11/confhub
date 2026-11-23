using ConfHub.Domain.Sessions;
using FluentValidation;

namespace ConfHub.Application.Speaking.RespondInvitation;

public sealed class RespondInvitationCommandValidator : AbstractValidator<RespondInvitationCommand>
{
    public RespondInvitationCommandValidator()
    {
        RuleFor(command => command.Response)
            .Must(response => response is nameof(InvitationStatus.Accepted) or nameof(InvitationStatus.Declined))
            .WithErrorCode("InvalidResponse")
            .WithMessage("Response must be Accepted or Declined.");
    }
}
