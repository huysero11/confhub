using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.RejectRegistrations;

public sealed class RejectRegistrationsCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IRepository<Registration> registrationRepository,
    IRepository<TicketType> ticketTypeRepository,
    WaitlistPromoter waitlistPromoter,
    VenueClock venueClock) : IRequestHandler<RejectRegistrationsCommand, RegistrationBatchResponse>
{
    public async Task<RegistrationBatchResponse> Handle(RejectRegistrationsCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();
        RegistrationAccess.EnsureCanReview(conference, venueClock.UtcNow);

        var requestedIds = request.RegistrationIds.Distinct().ToList();
        var registrations = await registrationRepository.ListAsync(
            new RegistrationsByIdsSpec(conference.Id, requestedIds), cancellationToken);

        // ---------- TỪ CHỐI ----------
        // releasedTicketTypeIds: mỗi phần tử là một chỗ được nhả, vd [Vé thường, Vé thường, Vé SV].
        var changedCount = 0;
        var releasedTicketTypeIds = new List<Guid>();
        foreach (var registration in registrations)
        {
            if (registration.Status != RegistrationStatus.Pending && registration.Status != RegistrationStatus.Waitlisted)
            {
                continue;
            }

            if (registration.Reject())
            {
                releasedTicketTypeIds.Add(registration.TicketTypeId);
            }

            changedCount++;
        }

        // ---------- NHẢ CHỖ, ĐÔN DANH SÁCH CHỜ (BR51) ----------
        // Nhả hết chỗ của một loại vé rồi mới đôn, để người chờ nhận đủ mọi chỗ vừa trống.
        var promotedCount = 0;
        if (releasedTicketTypeIds.Count > 0)
        {
            var ticketTypes = await ticketTypeRepository.ListAsync(
                new TicketTypesByIdsSpec(releasedTicketTypeIds.Distinct().ToList()), cancellationToken);
            foreach (var ticketType in ticketTypes)
            {
                foreach (var releasedTicketTypeId in releasedTicketTypeIds)
                {
                    if (releasedTicketTypeId == ticketType.Id)
                    {
                        ticketType.ReleaseSeat();
                    }
                }

                promotedCount += await waitlistPromoter.PromoteAsync(conference, ticketType, cancellationToken);
            }
        }

        // Một lần lưu: trạng thái, dấu quan tâm bị xóa, số chỗ, người được đôn, email (outbox).
        await registrationRepository.SaveChangesAsync(cancellationToken);

        return new RegistrationBatchResponse(changedCount, requestedIds.Count - changedCount, promotedCount);
    }
}
