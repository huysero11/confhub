namespace ConfHub.Application.Sessions;

public sealed record SessionSpeakerResponse(Guid SpeakerId, string FullName, string InvitationStatus);
