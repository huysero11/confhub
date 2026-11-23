namespace ConfHub.Application.Common.Email;

public sealed record SpeakerRemovedEmail(
    string Email,
    string FullName,
    string ConferenceNameVi,
    string ConferenceNameEn,
    string SessionTitleVi,
    string SessionTitleEn,
    string OrganizerName);
