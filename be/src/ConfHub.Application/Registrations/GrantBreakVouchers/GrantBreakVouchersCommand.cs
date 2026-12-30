using MediatR;

namespace ConfHub.Application.Registrations.GrantBreakVouchers;

public sealed record GrantBreakVouchersCommand(Guid ConferenceId, Guid BreakSlotId) : IRequest;
