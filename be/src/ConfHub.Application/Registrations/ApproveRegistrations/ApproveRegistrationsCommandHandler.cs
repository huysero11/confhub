using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.ApproveRegistrations;

public sealed class ApproveRegistrationsCommandHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IRepository<Registration> registrationRepository,
    VenueClock venueClock) : IRequestHandler<ApproveRegistrationsCommand, RegistrationBatchResponse>
{
    public async Task<RegistrationBatchResponse> Handle(ApproveRegistrationsCommand request, CancellationToken cancellationToken)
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

        // Dòng đã đổi trạng thái (BTC mở 2 tab, vừa được đôn…) hoặc Id lạ thì bỏ qua, không báo lỗi cả lô (BR57).
        var changedCount = 0;
        foreach (var registration in registrations)
        {
            if (registration.Status == RegistrationStatus.Pending)
            {
                registration.Approve();
                changedCount++;
            }
        }

        // Duyệt không đổi số chỗ: người chờ duyệt đã giữ chỗ từ lúc đăng ký (BR50).
        await registrationRepository.SaveChangesAsync(cancellationToken);

        return new RegistrationBatchResponse(changedCount, requestedIds.Count - changedCount, 0);
    }
}
