using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using MediatR;

namespace ConfHub.Application.Rooms.DeleteRoom;

public sealed class DeleteRoomCommandHandler(
    IRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<Room> roomRepository,
    IRepository<ScheduleVersion> versionRepository) : IRequestHandler<DeleteRoomCommand>
{
    public async Task Handle(DeleteRoomCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var room = await roomRepository.GetByIdAsync(request.RoomId, cancellationToken);
        if (room is null || room.ConferenceId != conference.Id)
        {
            throw new NotFoundException(nameof(Room), request.RoomId);
        }

        // Khóa ngoại phòng ← vị trí lịch là NO ACTION: chuyển các vị trí ở phòng này về chưa xếp trước (BR78).
        // Cùng DbContext nên DeleteAsync lưu luôn các bản lịch vừa đổi trong một giao dịch.
        var versions = await versionRepository.ListAsync(new ScheduleVersionsUsingRoomSpec(room.Id), cancellationToken);
        foreach (var version in versions)
        {
            version.UnplaceRoom(room.Id, UnplacedReasons.FromCode(UnplacedReasons.RoomRemoved));
        }

        await roomRepository.DeleteAsync(room, cancellationToken);
    }
}
