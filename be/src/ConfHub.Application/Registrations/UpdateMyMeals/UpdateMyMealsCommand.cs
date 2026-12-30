using MediatR;

namespace ConfHub.Application.Registrations.UpdateMyMeals;

public sealed record UpdateMyMealsCommand(Guid ConferenceId, List<Guid> BreakIds) : IRequest;
