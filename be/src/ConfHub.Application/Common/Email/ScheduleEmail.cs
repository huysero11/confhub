namespace ConfHub.Application.Common.Email;

// Email khi công bố lịch (BR75), một email mỗi người (gộp vai người tham dự + diễn giả).
// Lần đầu: Sessions = phiên người nhận trình bày (chỉ có vị trí mới). Công bố lại: Sessions = phiên liên quan bị đổi
// vị trí (cũ → mới).
public sealed record ScheduleEmail(
    string Email,
    string FullName,
    Guid ConferenceId,
    string ConferenceNameVi,
    string ConferenceNameEn,
    bool IsFirstPublish,
    bool IsAttendee,
    IReadOnlyList<ScheduleEmailSession> Sessions);
