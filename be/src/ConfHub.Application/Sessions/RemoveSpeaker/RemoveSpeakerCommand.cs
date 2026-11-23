using MediatR;

namespace ConfHub.Application.Sessions.RemoveSpeaker;

public sealed record RemoveSpeakerCommand(Guid ConferenceId, Guid SessionId, Guid SpeakerId) : IRequest;
