namespace ConfHub.Application.Common.Email;

public sealed record SpeakerInvitationEmail(
    string Email,
    string FullName,
    string ConferenceNameVi,
    string ConferenceNameEn,
    string SessionTitleVi,
    string SessionTitleEn,
    int DurationMinutes,
    DateOnly FirstDate,
    DateOnly LastDate,
    string OrganizerName);
