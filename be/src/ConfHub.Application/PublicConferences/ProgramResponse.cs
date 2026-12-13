using ConfHub.Application.Schedules;

namespace ConfHub.Application.PublicConferences;

// MyInterestSessionIds: null khi chưa đăng nhập / chưa đăng ký (giao diện không hiện sao "Quan tâm").
public sealed record ProgramResponse(
    bool IsScheduled,
    List<ProgramTrackResponse> Tracks,
    List<ScheduleDayResponse> Days,
    List<ProgramSessionResponse> Sessions,
    List<Guid>? MyInterestSessionIds,
    bool CanEditInterests);
