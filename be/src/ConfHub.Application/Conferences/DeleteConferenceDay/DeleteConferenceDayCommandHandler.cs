using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Conferences.DeleteConferenceDay;

public sealed class DeleteConferenceDayCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository) : IRequestHandler<DeleteConferenceDayCommand>
{
    public async Task Handle(DeleteConferenceDayCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var day = conference.FindDay(request.DayId)
            ?? throw new NotFoundException(nameof(ConferenceDay), request.DayId);
        conference.RemoveDay(day.Id);

        // Khóa ngoại ngày ← vị trí lịch là NO ACTION: chuyển các vị trí trong ngày này về chưa xếp (BR78).
        var versions = await versionRepository.ListAsync(new ScheduleVersionsUsingDaySpec(day.Id), cancellationToken);
        foreach (var version in versions)
        {
            version.UnplaceDay(day.Id, UnplacedReasons.FromCode(UnplacedReasons.DayRemoved));
        }

        await conferenceRepository.SaveChangesAsync(cancellationToken);
    }
}
