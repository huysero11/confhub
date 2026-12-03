using Ardalis.Specification;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

public static class WaitlistPositions
{
    // Vị trí chờ của từng đăng ký Waitlisted (1 = được đôn trước nhất), tính trong cùng loại vé — một truy vấn.
    public static async Task<Dictionary<Guid, int>> LoadAsync(
        IReadRepositoryBase<Registration> registrationRepository,
        List<Guid> ticketTypeIds,
        CancellationToken cancellationToken)
    {
        var positions = new Dictionary<Guid, int>();
        if (ticketTypeIds.Count == 0)
        {
            return positions;
        }

        // Danh sách đã sắp theo thời điểm đăng ký → đếm dần trong từng loại vé.
        var entries = await registrationRepository.ListAsync(new WaitlistEntriesSpec(ticketTypeIds), cancellationToken);
        var countsByTicketType = new Dictionary<Guid, int>();
        foreach (var entry in entries)
        {
            countsByTicketType.TryGetValue(entry.TicketTypeId, out var count);
            countsByTicketType[entry.TicketTypeId] = count + 1;
            positions[entry.RegistrationId] = count + 1;
        }

        return positions;
    }
}
