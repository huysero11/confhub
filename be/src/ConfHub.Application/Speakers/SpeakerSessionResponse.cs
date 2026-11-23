namespace ConfHub.Application.Speakers;

public sealed record SpeakerSessionResponse(Guid SessionId, string TitleVi, string TitleEn, string InvitationStatus);
