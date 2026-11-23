using MediatR;

namespace ConfHub.Application.Sessions.ReinviteSpeaker;

public sealed record ReinviteSpeakerCommand(Guid ConferenceId, Guid SessionId, Guid SpeakerId) : IRequest;
