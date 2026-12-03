namespace ConfHub.Application.Registrations;

public sealed record RegistrationBatchResponse(int ChangedCount, int SkippedCount, int PromotedCount);
