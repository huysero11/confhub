using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.UpdateMyPreferences;

public sealed class UpdateMyPreferencesCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IRepository<Registration> registrationRepository,
    VenueClock venueClock) : IRequestHandler<UpdateMyPreferencesCommand>
{
    public async Task Handle(UpdateMyPreferencesCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var registration = await RegistrationAccess.FindMineAsync(registrationRepository, request.ConferenceId, userId, cancellationToken);
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = PublicConferenceAccess.EnsurePublic(conference, request.ConferenceId);
        conference.EnsureNotFinished();
        RegistrationAccess.EnsureAcceptingRegistrations(conference, venueClock.UtcNow);

        registration.UpdatePreferences(
            RegistrationInputs.ToDietType(request.DietType),
            RegistrationInputs.ToAllergies(request.Allergies));

        await registrationRepository.SaveChangesAsync(cancellationToken);
    }
}
