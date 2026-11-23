using MediatR;

namespace ConfHub.Application.Sessions.SendSpeakerInvitationEmail;

public sealed record SendSpeakerInvitationEmailCommand(Guid SessionId, Guid SpeakerId) : IRequest;
