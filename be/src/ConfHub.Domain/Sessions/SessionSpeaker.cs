using ConfHub.Domain.Common;

namespace ConfHub.Domain.Sessions;

// class này nghĩa là: người X là diễn giả của phiên Y, và có trạng thái đã nhận lời mời hay chưa
public sealed class SessionSpeaker : BaseEntity
{
    internal SessionSpeaker(Guid sessionId, Guid speakerId)
    {
        SessionId = sessionId;
        SpeakerId = speakerId;
        InvitationStatus = InvitationStatus.Pending;
    }

    private SessionSpeaker()
    {
    }

    public Guid SessionId { get; private set; }
    public Guid SpeakerId { get; private set; }
    public InvitationStatus InvitationStatus { get; private set; }

    internal void ChangeStatus(InvitationStatus status)
    {
        InvitationStatus = status;
    }
}
