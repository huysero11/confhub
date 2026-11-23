using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;
using MediatR;

namespace ConfHub.Application.Speakers.GetConferenceSpeakers;

public sealed class GetConferenceSpeakersQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<User> userRepository,
    IReadRepository<SpeakerAvailability> availabilityRepository)
    : IRequestHandler<GetConferenceSpeakersQuery, List<ConferenceSpeakerResponse>>
{
    public async Task<List<ConferenceSpeakerResponse>> Handle(
        GetConferenceSpeakersQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        var profiles = await SpeakerProfileLoader.LoadForSessionsAsync(userRepository, sessions, cancellationToken);
        var allAvailabilities = await availabilityRepository.ListAsync(
            new AvailabilitiesByDaysSpec(SpeakerAvailabilityService.GetDayIds(conference)), cancellationToken);

        var response = new List<ConferenceSpeakerResponse>();
        foreach (var profile in profiles.Values)
        {
            var speakerSessions = new List<SpeakerSessionResponse>();
            foreach (var session in sessions)
            {
                var sessionSpeaker = session.FindSessionSpeaker(profile.Id);
                if (sessionSpeaker is not null)
                {
                    speakerSessions.Add(new SpeakerSessionResponse(
                        session.Id,
                        session.TitleVi,
                        session.TitleEn,
                        sessionSpeaker.InvitationStatus.ToString()));
                }
            }

            var speakerAvailabilities = new List<SpeakerAvailability>();
            foreach (var availability in allAvailabilities)
            {
                if (availability.SpeakerId == profile.Id)
                {
                    speakerAvailabilities.Add(availability);
                }
            }

            var availabilityResponse = SpeakerAvailabilityService.BuildResponse(conference, speakerAvailabilities, sessions, profile.Id);
            response.Add(new ConferenceSpeakerResponse(
                profile.Id,
                profile.FullName,
                profile.Email,
                profile.Organization,
                speakerSessions,
                availabilityResponse));
        }

        // Sắp ổn định theo mã ký tự; giao diện sắp lại theo tiếng Việt / tiếng Anh khi hiển thị.
        response.Sort((first, second) => string.CompareOrdinal(first.FullName, second.FullName));
        return response;
    }
}
