using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Rooms.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;

namespace ConfHub.Application.Schedules;

// BR62 dùng chung cho chạy mới (UC15) và xếp lại (UC19): có phòng, có phiên, không có lần chạy khác, chưa quá
// 10 bản nháp. Trả số của bản sắp tạo.
public sealed class ScheduleRunStarter(
    IReadRepository<Room> roomRepository,
    IReadRepository<Session> sessionRepository,
    IRepository<ScheduleVersion> versionRepository)
{
    public async Task<int> CheckAndGetNextNumberAsync(Guid conferenceId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var roomCount = await roomRepository.CountAsync(new RoomsByConferenceSpec(conferenceId), cancellationToken);
        if (roomCount == 0)
        {
            throw new DomainException(ScheduleErrorCodes.NoRooms, "The conference has no rooms.");
        }

        var sessionCount = await sessionRepository.CountAsync(new SessionsByConferenceSpec(conferenceId), cancellationToken);
        if (sessionCount == 0)
        {
            throw new DomainException(RegistrationErrorCodes.NoSessions, "The conference has no sessions.");
        }

        var versions = await versionRepository.ListAsync(new ScheduleVersionsByConferenceSpec(conferenceId), cancellationToken);
        var lastNumber = 0;
        var draftOrFailedCount = 0;
        foreach (var version in versions)
        {
            lastNumber = Math.Max(lastNumber, version.Number);

            // Bản Running quá hạn (máy chủ khởi động lại giữa chừng) phải ghi thành Failed trước:
            // CSDL chỉ cho mỗi hội nghị một bản Running. Bên gọi lưu thay đổi này cùng lúc thêm bản mới (cùng DbContext).
            if (version.Status == ScheduleVersionStatus.Running)
            {
                if (version.GetStatus(nowUtc) != ScheduleVersionStatus.Failed)
                {
                    throw new ConflictException(ScheduleErrorCodes.ScheduleRunInProgress, "Another scheduling run is in progress.");
                }

                version.MarkFailed();
            }

            if (version.Status == ScheduleVersionStatus.Draft || version.Status == ScheduleVersionStatus.Failed)
            {
                draftOrFailedCount++;
            }
        }

        if (draftOrFailedCount >= ScheduleVersion.MaxDrafts)
        {
            throw new DomainException(ScheduleErrorCodes.TooManyDrafts, "Delete older drafts before running again.");
        }

        return lastNumber + 1;
    }
}
