using MediatR;

namespace ConfHub.Application.Registrations.GrantIncludedVouchers;

public sealed record GrantIncludedVouchersCommand(Guid RegistrationId) : IRequest;
