using MediatR;

namespace ConfHub.Application.Registrations.UpdateMyPreferences;

public sealed record UpdateMyPreferencesCommand(Guid ConferenceId,
    string DietType,
    List<string> Allergies) : IRequest;
