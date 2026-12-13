namespace ConfHub.Application.Registrations;

public sealed record AgendaUnscheduledResponse(
    Guid SessionId,
    string TitleVi,
    string TitleEn,
    int? ColorIndex,
    int DurationMinutes,
    List<string> SpeakerNames);
