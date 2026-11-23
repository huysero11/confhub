using MediatR;

namespace ConfHub.Application.Sessions.SendSpeakerRemovedEmail;

public sealed record SendSpeakerRemovedEmailCommand(Guid SessionId, Guid SpeakerId) : IRequest;
