using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

// BR51: có chỗ trống thì đôn người chờ lâu nhất của loại vé, lặp tới khi hết chỗ hoặc hết người chờ.
// Không tự lưu: handler gọi lưu một lần cho cả việc nhả chỗ lẫn đôn (cùng DbContext, cùng giao dịch).
public sealed class WaitlistPromoter(IRepository<Registration> registrationRepository)
{
    public async Task<int> PromoteAsync(Conference conference, TicketType ticketType, CancellationToken cancellationToken)
    {
        if (ticketType.Remaining == 0)
        {
            return 0;
        }

        var waitlisted = await registrationRepository.ListAsync(
            new WaitlistedRegistrationsSpec(ticketType.Id), cancellationToken);

        var promotedCount = 0;
        foreach (var registration in waitlisted)
        {
            // CSDL còn ghi Waitlisted nhưng trong lần xử lý này vừa bị từ chối (chưa lưu) → bỏ qua.
            if (registration.Status != RegistrationStatus.Waitlisted)
            {
                continue;
            }

            if (!ticketType.TryHoldSeat())
            {
                break;
            }

            registration.PromoteFromWaitlist(conference.RequireApproval);
            promotedCount++;
        }

        return promotedCount;
    }
}
