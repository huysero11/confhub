using FluentValidation;

namespace ConfHub.Application.Registrations.UpdateMyInterests;

public sealed class UpdateMyInterestsCommandValidator : AbstractValidator<UpdateMyInterestsCommand>
{
    public UpdateMyInterestsCommandValidator()
    {
        RuleFor(command => command.SessionIds).SessionIdList();
    }
}
