using MediatR;

namespace ConfHub.Application.Schedules.RefreshConferenceStatuses;

// Job định kỳ gửi (BR81).
public sealed record RefreshConferenceStatusesCommand : IRequest;
