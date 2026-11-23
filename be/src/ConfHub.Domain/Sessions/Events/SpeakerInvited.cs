using ConfHub.Domain.Common;

namespace ConfHub.Domain.Sessions.Events;

public sealed record SpeakerInvited(Guid SessionId, Guid SpeakerId) : IDomainEvent;
