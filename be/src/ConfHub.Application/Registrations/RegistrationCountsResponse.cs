namespace ConfHub.Application.Registrations;

public sealed record RegistrationCountsResponse(int Pending, int Approved, int Waitlisted, int Rejected);
