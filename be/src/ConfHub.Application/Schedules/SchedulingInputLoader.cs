using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Application.Speakers.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;

namespace ConfHub.Application.Schedules;

public sealed class SchedulingInputLoader(
    IReadRepository<Room> roomRepository,
    IReadRepository<Session> sessionRepository,
    IReadRepository<SpeakerAvailability> availabilityRepository,
    IReadRepository<Registration> registrationRepository)
{
    // Hội nghị phải được tải kèm các ngày + khung nghỉ (ConferenceWithDaysByIdSpec).
    public async Task<SchedulingInput> LoadAsync(Conference conference, CancellationToken cancellationToken)
    {
        var days = conference.Days.OrderBy(day => day.Date).ToList();
        var dayIds = new List<Guid>();
        foreach (var day in days)
        {
            dayIds.Add(day.Id);
        }

        var rooms = await roomRepository.ListAsync(new RoomsByConferenceSpec(conference.Id), cancellationToken);
        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        var availabilities = await availabilityRepository.ListAsync(new AvailabilitiesByDaysSpec(dayIds), cancellationToken);
        var interestPairs = await registrationRepository.ListAsync(new ApprovedInterestPairsSpec(conference.Id), cancellationToken);

        return new SchedulingInput(days, rooms, sessions, availabilities, interestPairs);
    }
}
