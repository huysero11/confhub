namespace ConfHub.Application.Registrations;

public sealed record MyAgendaResponse(
    bool IsScheduled,
    string RegistrationStatus,
    int ConflictPairCount,
    bool CanEditInterests,
    List<AgendaDayResponse> Days,
    List<AgendaUnscheduledResponse> Unscheduled);
