namespace ConfHub.Application.PublicConferences;

// MyInterestSessionIds: null khi chưa đăng nhập / chưa đăng ký (giao diện không hiện sao "Quan tâm").
public sealed record ProgramResponse(
    List<ProgramTrackResponse> Tracks,
    List<ProgramSessionResponse> Sessions,
    List<Guid>? MyInterestSessionIds,
    bool CanEditInterests);
