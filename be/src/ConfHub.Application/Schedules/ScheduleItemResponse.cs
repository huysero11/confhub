namespace ConfHub.Application.Schedules;

// Một phiên của hội nghị trên lưới lịch. IsNew: phiên thêm sau lần chạy, chưa có dòng trong bản (BR67).
// InterestCount: số người ĐÃ DUYỆT quan tâm — đúng dữ liệu thuật toán dùng (BR56), khác cột "Quan tâm" của G4.
// BasePlacement: vị trí ở bản gốc khi phiên bị dời (nhãn "Đã dời" — BR79), còn lại null.
public sealed record ScheduleItemResponse(
    Guid SessionId,
    string TitleVi,
    string TitleEn,
    Guid? TrackId,
    int DurationMinutes,
    int Size,
    bool SizeIsEstimated,
    int InterestCount,
    List<ScheduleSpeakerResponse> Speakers,
    SchedulePlacementResponse? Placement,
    bool IsLocked,
    Dictionary<string, int>? UnplacedReason,
    bool IsNew,
    SchedulePlacementResponse? BasePlacement);
