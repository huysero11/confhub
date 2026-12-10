using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;
using MediatR;

namespace ConfHub.Application.Speaking.RespondInvitation;

public sealed class RespondInvitationCommandHandler(
    ICurrentUser currentUser,
    IRepository<Session> sessionRepository,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<SpeakerAvailability> availabilityRepository)
    : IRequestHandler<RespondInvitationCommand, RespondInvitationResponse>
{
    public async Task<RespondInvitationResponse> Handle(RespondInvitationCommand request, CancellationToken cancellationToken)
    {
        // SpeakerId lấy từ token; phiên không mời người gọi trả 404 như phiên không tồn tại.
        var speakerId = currentUser.UserId;
        var session = await sessionRepository.FirstOrDefaultAsync(
            new SessionWithSpeakersByIdSpec(request.SessionId), cancellationToken);
        if (session is null || session.FindSessionSpeaker(speakerId) is null)
        {
            throw new NotFoundException(nameof(Session), request.SessionId);
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(session.ConferenceId), cancellationToken)
            ?? throw new InvalidOperationException("The session must belong to a conference.");
        conference.EnsureNotFinished();

        var response = Enum.Parse<InvitationStatus>(request.Response);
        session.RespondInvitation(speakerId, response);
        await sessionRepository.SaveChangesAsync(cancellationToken);

        // Giao diện nhắc khai giờ rảnh sau khi nhận lời nếu người đó chưa khai (UC06 bước 5).
        var availabilityDeclared = await availabilityRepository.AnyAsync(
            new AvailabilitiesBySpeakerSpec(speakerId, SpeakerAvailabilityService.GetDayIds(conference)), cancellationToken);

        return new RespondInvitationResponse(response.ToString(), availabilityDeclared);
    }
}
