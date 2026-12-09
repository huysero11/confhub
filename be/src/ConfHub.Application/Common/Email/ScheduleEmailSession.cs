namespace ConfHub.Application.Common.Email;

// Vị trí null = chưa có giờ (phiên bị gỡ khỏi lịch khi xóa phòng / ngày).
public sealed record ScheduleEmailSession(
    string TitleVi,
    string TitleEn,
    bool IsSpeaker,
    ScheduleEmailPlacement? OldPlacement,
    ScheduleEmailPlacement? NewPlacement);
