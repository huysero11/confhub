namespace ConfHub.Application.Registrations;

// ColorIndex: màu track (null = phiên không có track). ConflictsWith: Id các phiên quan tâm trùng giờ với phiên này.
public sealed record AgendaItemResponse(
    Guid SessionId,
    string TitleVi,
    string TitleEn,
    int? ColorIndex,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string RoomName,
    List<string> SpeakerNames,
    List<Guid> ConflictsWith);
