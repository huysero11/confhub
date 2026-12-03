using FluentValidation;

namespace ConfHub.Application.Registrations.UpdateMyPreferences;

public sealed class UpdateMyPreferencesCommandValidator : AbstractValidator<UpdateMyPreferencesCommand>
{
    public UpdateMyPreferencesCommandValidator()
    {
        RuleFor(command => command.DietType).DietTypeName();
        RuleFor(command => command.Allergies).AllergyNames();
    }
}
