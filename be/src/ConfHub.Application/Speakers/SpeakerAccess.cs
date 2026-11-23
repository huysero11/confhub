using ConfHub.Application.Common.Exceptions;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Speakers;

// BR36: ai được xem / khai giờ rảnh của một người trong hội nghị. Không đủ điều kiện → 404 (không lộ dữ liệu).
public static class SpeakerAccess
{
    // Diễn giả tự khai: còn ít nhất 1 lời mời Pending / Accepted trong hội nghị.
    public static void EnsureCanDeclare(IEnumerable<Session> conferenceSessions, Guid speakerId, Guid conferenceId)
    {
        foreach (var session in conferenceSessions)
        {
            var sessionSpeaker = session.FindSessionSpeaker(speakerId);
            if (sessionSpeaker is not null && sessionSpeaker.InvitationStatus != InvitationStatus.Declined)
            {
                return;
            }
        }

        throw new NotFoundException("Invitation", conferenceId);
    }

    // BTC sửa thay: người đó có lời mời (mọi trạng thái) trong hội nghị.
    public static void EnsureInvited(IEnumerable<Session> conferenceSessions, Guid speakerId)
    {
        foreach (var session in conferenceSessions)
        {
            if (session.FindSessionSpeaker(speakerId) is not null)
            {
                return;
            }
        }

        throw new NotFoundException("Speaker", speakerId);
    }
}
