namespace ConfHub.Domain.Registrations;

// Cancelled: người tham dự hủy (UC42) — làm ở G9.
public enum RegistrationStatus
{
    Pending,
    Approved,
    Waitlisted,
    Rejected,
    Cancelled
}
