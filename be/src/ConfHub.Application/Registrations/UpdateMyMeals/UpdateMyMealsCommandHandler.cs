using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.UpdateMyMeals;

public sealed class UpdateMyMealsCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IRepository<Registration> registrationRepository,
    VenueClock venueClock) : IRequestHandler<UpdateMyMealsCommand>
{
    public async Task Handle(UpdateMyMealsCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var registration = await RegistrationAccess.FindMineAsync(registrationRepository, request.ConferenceId, userId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);
        conference.EnsureNotFinished();
        RegistrationAccess.EnsureAcceptingRegistrations(conference, venueClock.UtcNow);
        RegistrationAccess.EnsureBreaksSelectable(conference, request.BreakIds, "BreakIds");

        registration.ReplaceOptionalMeals(conference.GetSelectableBreakIds(), request.BreakIds);
        await registrationRepository.SaveChangesAsync(cancellationToken);
    }
}
