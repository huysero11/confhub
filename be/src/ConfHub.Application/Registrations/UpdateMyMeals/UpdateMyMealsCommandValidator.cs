using FluentValidation;

namespace ConfHub.Application.Registrations.UpdateMyMeals;

public sealed class UpdateMyMealsCommandValidator : AbstractValidator<UpdateMyMealsCommand>
{
    public UpdateMyMealsCommandValidator()
    {
        RuleFor(command => command.BreakIds).BreakIdList();
    }
}
