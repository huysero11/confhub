using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleEmailRecipients;

// Consumer ScheduleChanged gọi (không có người gọi — không dùng ICurrentUser).
public sealed record GetScheduleEmailRecipientsQuery(Guid VersionId, Guid? PreviousVersionId) : IRequest<List<Guid>>;
