using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Conferences.RemoveBreakService;

public sealed class RemoveBreakServiceCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<Registration> registrationRepository) : IRequestHandler<RemoveBreakServiceCommand>
{
    public async Task Handle(RemoveBreakServiceCommand request, CancellationToken cancellationToken)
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
        conference.RemoveBreakService(day.Id, request.BreakId);

        // Khung nghỉ vẫn còn nên CSDL không tự xóa voucher; xóa ở đây, cùng lần lưu (BR94).
        var registrations = await registrationRepository.ListAsync(
            new RegistrationsWithVoucherSpec(request.BreakId), cancellationToken);
        foreach (var registration in registrations)
        {
            registration.RemoveVoucher(request.BreakId);
        }

        await conferenceRepository.SaveChangesAsync(cancellationToken);
    }
}
