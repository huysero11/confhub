namespace ConfHub.Application.Common.Email;

public sealed record RegistrationRejectedEmail(
    string Email,
    string FullName,
    string ConferenceNameVi,
    string ConferenceNameEn);
