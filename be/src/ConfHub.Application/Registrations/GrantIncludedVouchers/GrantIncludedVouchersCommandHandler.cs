using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.GrantIncludedVouchers;

// Một đăng ký vừa được duyệt → cấp voucher mọi khung "gồm trong vé" (BR96).
public sealed class GrantIncludedVouchersCommandHandler(
    IRepository<Registration> registrationRepository,
    IReadRepository<Conference> conferenceRepository) : IRequestHandler<GrantIncludedVouchersCommand>
{
    public async Task Handle(GrantIncludedVouchersCommand request, CancellationToken cancellationToken)
    {
        var registration = await registrationRepository.FirstOrDefaultAsync(
            new RegistrationWithVouchersByIdSpec(request.RegistrationId), cancellationToken);
        if (registration is null || registration.Status != RegistrationStatus.Approved)
        {
            return;
        }

        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(registration.ConferenceId), cancellationToken);
        if (conference is null)
        {
            return;
        }

        // Tin nhắn có thể được giao hai lần: khung đã có voucher thì GrantVoucher bỏ qua.
        foreach (var breakId in conference.GetIncludedBreakIds())
        {
            registration.GrantVoucher(breakId);
        }

        await registrationRepository.SaveChangesAsync(cancellationToken);
    }
}
