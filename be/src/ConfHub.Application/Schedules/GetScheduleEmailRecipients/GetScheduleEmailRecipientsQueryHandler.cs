using MediatR;

namespace ConfHub.Application.Schedules.GetScheduleEmailRecipients;

public sealed class GetScheduleEmailRecipientsQueryHandler(
    ScheduleEmailContextLoader contextLoader) : IRequestHandler<GetScheduleEmailRecipientsQuery, List<Guid>>
{
    public async Task<List<Guid>> Handle(GetScheduleEmailRecipientsQuery request, CancellationToken cancellationToken)
    {
        var context = await contextLoader.LoadAsync(request.VersionId, request.PreviousVersionId, cancellationToken);
        if (context is null)
        {
            return [];
        }

        return new List<Guid>(context.Audience.RecipientUserIds);
    }
}
