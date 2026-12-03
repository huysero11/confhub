using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Sessions.GetSession;

public sealed class GetSessionQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<User> userRepository,
    IReadRepository<Registration> registrationRepository) : IRequestHandler<GetSessionQuery, SessionDetailResponse>
{
    public async Task<SessionDetailResponse> Handle(GetSessionQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var session = await sessionRepository.FirstOrDefaultAsync(new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        session = SessionAccess.EnsureInConference(session, conference.Id, request.SessionId);

        var profiles = await SpeakerProfileLoader.LoadForSessionsAsync(userRepository, [session], cancellationToken);

        var speakers = new List<SessionSpeakerDetailResponse>();
        foreach (var sessionSpeaker in session.SessionSpeakers)
        {
            var profile = profiles[sessionSpeaker.SpeakerId];
            speakers.Add(new SessionSpeakerDetailResponse(
                sessionSpeaker.SpeakerId,
                profile.FullName,
                profile.Email,
                profile.Organization,
                sessionSpeaker.InvitationStatus.ToString()));
        }

        // Hộp xóa phiên nêu số người quan tâm (BR61).
        var interestCount = await registrationRepository.CountAsync(
            new RegistrationsInterestedInSessionSpec(session.Id), cancellationToken);

        return new SessionDetailResponse(
            session.Id,
            session.TitleVi,
            session.TitleEn,
            session.AbstractVi,
            session.AbstractEn,
            session.TrackId,
            session.DurationMinutes,
            session.ExpectedSize,
            speakers,
            interestCount);
    }
}
