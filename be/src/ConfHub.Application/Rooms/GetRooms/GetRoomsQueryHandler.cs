using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Rooms.GetRooms;

public sealed class GetRoomsQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Room> roomRepository,
    IReadRepository<ScheduleVersion> versionRepository) : IRequestHandler<GetRoomsQuery, List<RoomListItemResponse>>
{
    public async Task<List<RoomListItemResponse>> Handle(GetRoomsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var rooms = await roomRepository.ListAsync(new RoomsByConferenceSpec(conference.Id), cancellationToken);

        var publishedSessionCounts = new Dictionary<Guid, int>();
        var publishedVersion = await versionRepository.FirstOrDefaultAsync(
            new PublishedScheduleVersionByConferenceSpec(conference.Id), cancellationToken);
        if (publishedVersion is not null)
        {
            foreach (var item in publishedVersion.Items)
            {
                if (item.RoomId.HasValue)
                {
                    publishedSessionCounts.TryGetValue(item.RoomId.Value, out var count);
                    publishedSessionCounts[item.RoomId.Value] = count + 1;
                }
            }
        }

        var responses = new List<RoomListItemResponse>();
        foreach (var room in rooms)
        {
            publishedSessionCounts.TryGetValue(room.Id, out var publishedSessionCount);
            responses.Add(new RoomListItemResponse(room.Id, room.Name, room.Capacity, publishedSessionCount));
        }

        return responses;
    }
}
