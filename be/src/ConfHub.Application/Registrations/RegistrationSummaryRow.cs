using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

public sealed record RegistrationSummaryRow(RegistrationStatus Status, DietType DietType, Allergies Allergies);
