using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions.Events;

namespace ConfHub.Domain.Sessions;

public sealed class Session : BaseEntity, IAggregateRoot
{
    public const int MaxSpeakers = 5;
    public const int MinDurationMinutes = 15;
    public const int MaxDurationMinutes = 240;
    private readonly List<SessionSpeaker> _sessionSpeakers = [];

    private Session()
    {
    }

    public Guid ConferenceId { get; private set; }
    public Guid? TrackId { get; private set; }
    public string TitleVi { get; private set; } = string.Empty;
    public string TitleEn { get; private set; } = string.Empty;
    public string? AbstractVi { get; private set; }
    public string? AbstractEn { get; private set; }
    public int DurationMinutes { get; private set; }
    public int? ExpectedSize { get; private set; }
    public IReadOnlyCollection<SessionSpeaker> SessionSpeakers => _sessionSpeakers.AsReadOnly();

    public bool HasAcceptedSpeaker
    {
        get
        {
            foreach (var sessionSpeaker in _sessionSpeakers)
            {
                if (sessionSpeaker.InvitationStatus == InvitationStatus.Accepted)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public static Session Create(Guid conferenceId, SessionDetails details)
    {
        var session = new Session
        {
            Id = Guid.CreateVersion7(),
            ConferenceId = conferenceId
        };

        session.Update(details);

        return session;
    }

    public void Update(SessionDetails details)
    {
        TrackId = details.TrackId;
        TitleVi = details.TitleVi.Trim();
        TitleEn = details.TitleEn.Trim();
        AbstractVi = TrimOrNull(details.AbstractVi);
        AbstractEn = TrimOrNull(details.AbstractEn);
        DurationMinutes = details.DurationMinutes;
        ExpectedSize = details.ExpectedSize;
    }

    // ---------- LỜI MỜI ----------
    public SessionSpeaker? FindSessionSpeaker(Guid speakerId)
    {
        return _sessionSpeakers.Find(sessionSpeaker => sessionSpeaker.SpeakerId == speakerId);
    }

    public void InviteSpeaker(Guid speakerId)
    {
        if (FindSessionSpeaker(speakerId) is not null)
        {
            throw new InvalidOperationException("The speaker is already invited to the session.");
        }

        if (_sessionSpeakers.Count >= MaxSpeakers)
        {
            throw new DomainException(ConferenceErrorCodes.TooManySpeakers, "A session can have at most 5 speakers.");
        }

        _sessionSpeakers.Add(new SessionSpeaker(Id, speakerId));
        AddDomainEvent(new SpeakerInvited(Id, speakerId));
    }

    public void ReinviteSpeaker(Guid speakerId)
    {
        var sessionSpeaker = FindSessionSpeaker(speakerId) ?? throw new InvalidOperationException("Speaker must be invited to the session.");
        if (sessionSpeaker.InvitationStatus != InvitationStatus.Declined)
        {
            throw CreateInvalidStatusException();
        }

        sessionSpeaker.ChangeStatus(InvitationStatus.Pending);
        AddDomainEvent(new SpeakerInvited(Id, speakerId));
    }

    public void RemoveSpeaker(Guid speakerId)
    {
        var sessionSpeaker = FindSessionSpeaker(speakerId) ?? throw new InvalidOperationException("Speaker must be invited to the session.");
        _sessionSpeakers.Remove(sessionSpeaker);
        if (sessionSpeaker.InvitationStatus != InvitationStatus.Declined)
        {
            AddDomainEvent(new SpeakerRemoved(Id, speakerId));
        }
    }

    // speaker trả lời lời mời. Chỉ cho: Pending → Accepted / Declined; Accepted → Declined (rút lui)
    public void RespondInvitation(Guid speakerId, InvitationStatus responseStatus)
    {
        var sessionSpeaker = FindSessionSpeaker(speakerId) ?? throw new InvalidOperationException("Speaker must be invited to the session.");
        var isPendingAnswer = sessionSpeaker.InvitationStatus == InvitationStatus.Pending && responseStatus != InvitationStatus.Pending;
        var isWithdrawal = sessionSpeaker.InvitationStatus == InvitationStatus.Accepted && responseStatus == InvitationStatus.Declined;

        if (!isPendingAnswer && !isWithdrawal)
        {
            throw CreateInvalidStatusException();
        }

        sessionSpeaker.ChangeStatus(responseStatus);
    }

    // ---------- HELPER ----------
    private static DomainException CreateInvalidStatusException()
    {
        return new DomainException(ConferenceErrorCodes.InvalidInvitationStatus, "The invitation cannot change to this status.");
    }

    private static string? TrimOrNull(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
