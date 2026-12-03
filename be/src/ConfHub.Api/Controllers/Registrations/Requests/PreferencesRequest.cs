namespace ConfHub.Api.Controllers.Registrations.Requests;

public sealed record PreferencesRequest(string DietType, List<string>? Allergies);
