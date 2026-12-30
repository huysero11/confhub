namespace ConfHub.Application.ServiceItems;

public sealed record SupplierResponse(Guid Id, string FullName, string? Organization, string Email);
