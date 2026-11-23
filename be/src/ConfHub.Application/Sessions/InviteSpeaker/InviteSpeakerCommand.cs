using ConfHub.Application.Common;
using MediatR;

namespace ConfHub.Application.Sessions.InviteSpeaker;

public sealed record InviteSpeakerCommand(Guid ConferenceId, Guid SessionId, string Email) : IRequest<CreatedIdResponse>;
