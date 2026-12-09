using ConfHub.Application.Rooms;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Speakers;

namespace ConfHub.Application.Schedules;

// Dữ liệu hiện tại của một hội nghị để dựng bài toán xếp lịch (BR63). Ngày đã sắp theo ngày tháng,
// phiên theo thứ tự tạo (thuật toán dùng thứ tự này khi hòa).
public sealed record SchedulingInput(
    IReadOnlyList<ConferenceDay> Days,
    IReadOnlyList<RoomResponse> Rooms,
    IReadOnlyList<Session> Sessions,
    IReadOnlyList<SpeakerAvailability> Availabilities,
    IReadOnlyList<InterestPair> InterestPairs)
{
    public Session? FindSession(Guid sessionId)
    {
        foreach (var session in Sessions)
        {
            if (session.Id == sessionId)
            {
                return session;
            }
        }

        return null;
    }

    public RoomResponse? FindRoom(Guid roomId)
    {
        foreach (var room in Rooms)
        {
            if (room.Id == roomId)
            {
                return room;
            }
        }

        return null;
    }

    public ConferenceDay? FindDay(Guid dayId)
    {
        foreach (var day in Days)
        {
            if (day.Id == dayId)
            {
                return day;
            }
        }

        return null;
    }
}
