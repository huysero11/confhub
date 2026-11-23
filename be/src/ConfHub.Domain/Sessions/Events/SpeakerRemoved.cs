using ConfHub.Domain.Common;

namespace ConfHub.Domain.Sessions.Events;

public sealed record SpeakerRemoved(Guid SessionId, Guid SpeakerId) : IDomainEvent;
