using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Speakers;
using MediatR;

namespace ConfHub.Application.Conferences.UpdateConferenceDay;

public sealed class UpdateConferenceDayCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    VenueClock venueClock,
    IRepository<SpeakerAvailability> availabilityRepository) : IRequestHandler<UpdateConferenceDayCommand>
{
    public async Task Handle(UpdateConferenceDayCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var day = conference.FindDay(request.DayId)
            ?? throw new NotFoundException(nameof(ConferenceDay), request.DayId);
        var hours = TimeRange.Create(request.StartTime, request.EndTime);
        var oldHours = day.Hours;
        conference.UpdateDay(day.Id, request.Date, hours, venueClock.Today, venueClock.TimeZone);

        // BR26: dòng giờ rảnh trùng đúng giờ cũ của cả ngày nghĩa là "rảnh cả ngày" → đổi theo giờ mới.
        // Hai repository dùng chung DbContext nên một lần SaveChanges lưu cả ngày lẫn giờ rảnh.
        if (oldHours != hours)
        {
            var dayAvailabilities = await availabilityRepository.ListAsync(new AvailabilitiesByDaysSpec([day.Id]), cancellationToken);
            foreach (var availability in dayAvailabilities)
            {
                if (availability.Time == oldHours)
                {
                    availability.ChangeTime(hours);
                }
            }
        }

        await conferenceRepository.SaveChangesAsync(cancellationToken);
    }
}
