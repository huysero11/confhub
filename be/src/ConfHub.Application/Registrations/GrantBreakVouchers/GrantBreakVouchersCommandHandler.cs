using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.GrantBreakVouchers;

// Một khung nghỉ vừa thành "gồm trong vé" → cấp bù voucher cho mọi người đã duyệt mà chưa có (BR94).
public sealed class GrantBreakVouchersCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    IRepository<Registration> registrationRepository) : IRequestHandler<GrantBreakVouchersCommand>
{
    public async Task Handle(GrantBreakVouchersCommand request, CancellationToken cancellationToken)
    {
        // Đọc lại trạng thái mới nhất: BTC có thể vừa đổi sang "tự chọn" hoặc gỡ suất trong lúc tin nhắn chờ.
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        if (conference is null || !conference.GetIncludedBreakIds().Contains(request.BreakSlotId))
        {
            return;
        }

        var registrations = await registrationRepository.ListAsync(
            new ApprovedRegistrationsWithoutVoucherSpec(conference.Id, request.BreakSlotId), cancellationToken);
        foreach (var registration in registrations)
        {
            registration.GrantVoucher(request.BreakSlotId);
        }

        await registrationRepository.SaveChangesAsync(cancellationToken);
    }
}
