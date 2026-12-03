using Ardalis.Specification;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

// Số liệu đếm theo lô cho các màn của BTC và trang công khai — một truy vấn mỗi hàm, không truy vấn trong vòng lặp.
public static class RegistrationCounts
{
    // Theo loại vé: số đăng ký (mọi trạng thái — BR44 khóa giá / xóa) và số người đang chờ.
    public static async Task<Dictionary<Guid, TicketTypeCount>> LoadByTicketTypeAsync(
        IReadRepositoryBase<Registration> registrationRepository,
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var rows = await registrationRepository.ListAsync(new TicketTypeStatusRowsSpec(conferenceId), cancellationToken);
        var counts = new Dictionary<Guid, TicketTypeCount>();
        foreach (var row in rows)
        {
            counts.TryGetValue(row.TicketTypeId, out var count);
            count ??= new TicketTypeCount(0, 0);
            var waitlistCount = row.Status == RegistrationStatus.Waitlisted ? count.WaitlistCount + 1 : count.WaitlistCount;
            counts[row.TicketTypeId] = new TicketTypeCount(count.RegistrationCount + 1, waitlistCount);
        }

        return counts;
    }

    // Theo phiên: số người đánh dấu quan tâm (người bị từ chối đã bị xóa dấu — BR56).
    // Chỉ đọc cột SessionId của các dấu quan tâm, không tải cả đăng ký.
    public static async Task<Dictionary<Guid, int>> LoadInterestsBySessionAsync(
        IReadRepositoryBase<Registration> registrationRepository,
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var sessionIds = await registrationRepository.ListAsync(new InterestSessionIdsSpec(conferenceId), cancellationToken);
        var counts = new Dictionary<Guid, int>();
        foreach (var sessionId in sessionIds)
        {
            counts.TryGetValue(sessionId, out var count);
            counts[sessionId] = count + 1;
        }

        return counts;
    }
}
