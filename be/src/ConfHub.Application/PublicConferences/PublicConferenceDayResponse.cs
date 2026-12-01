namespace ConfHub.Application.PublicConferences;

public sealed record PublicConferenceDayResponse(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime);
