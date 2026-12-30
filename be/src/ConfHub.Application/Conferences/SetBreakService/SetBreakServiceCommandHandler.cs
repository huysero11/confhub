using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.ServiceItems;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.ServiceItems;
using MediatR;

namespace ConfHub.Application.Conferences.SetBreakService;

public sealed class SetBreakServiceCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<ServiceItem> serviceItemRepository) : IRequestHandler<SetBreakServiceCommand>
{
    public async Task Handle(SetBreakServiceCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var day = conference.FindDay(request.DayId)
            ?? throw new NotFoundException(nameof(ConferenceDay), request.DayId);
        _ = day.FindBreak(request.BreakId)
            ?? throw new NotFoundException(nameof(BreakSlot), request.BreakId);
        var serviceItem = await ServiceItemAccess.LoadChosenAsync(
            serviceItemRepository, conference.Id, request.ServiceItemId, cancellationToken);

        // Thành "gồm trong vé" thì sự kiện BreakServiceIncluded đi cùng lần lưu; voucher được cấp ở nền.
        conference.SetBreakService(day.Id, request.BreakId, serviceItem, request.IsServiceOptional);
        await conferenceRepository.SaveChangesAsync(cancellationToken);
    }
}
