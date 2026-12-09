using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Common.Time;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Schedules.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using ConfHub.Scheduling.Constraints;
using MediatR;

namespace ConfHub.Application.Schedules.GetPlacementOptions;

public sealed class GetPlacementOptionsQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<ScheduleVersion> versionRepository,
    SchedulingInputLoader inputLoader,
    VenueClock venueClock) : IRequestHandler<GetPlacementOptionsQuery, PlacementOptionsResponse>
{
    public async Task<PlacementOptionsResponse> Handle(GetPlacementOptionsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        version = ScheduleVersionAccess.EnsureInConference(version, conference.Id, request.VersionId);
        version.EnsureEditable(venueClock.UtcNow);

        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var session = input.FindSession(request.SessionId)
            ?? throw new NotFoundException(nameof(Session), request.SessionId);

        var model = SchedulingModel.Build(input);
        var cells = new List<PlacementCellResponse>();
        var problem = model.Problem;
        if (problem is null || !model.TryGetSessionNumber(session.Id, out var sessionNumber))
        {
            return new PlacementOptionsResponse(cells);
        }

        // Dùng đúng bộ kiểm của thuật toán (một nguồn quy tắc). CheckPlacement tự bỏ qua vị trí cũ của phiên đang kéo.
        var (schedule, _) = model.ToSchedule(version.Items);
        var checker = new ConstraintChecker(problem);
        foreach (var slot in problem.Timeline.Slots)
        {
            // Chỉ các mốc mà phiên kết thúc trước giờ đóng ngày: ô kéo dài quá giờ đóng không vẽ được trên lưới (BR70).
            if (slot.StartMinute + session.DurationMinutes > problem.Days[slot.DayIndex].EndMinute)
            {
                continue;
            }

            foreach (var room in problem.Rooms)
            {
                var violations = checker.CheckPlacement(schedule, sessionNumber, slot.Index, room.Id);
                cells.Add(new PlacementCellResponse(
                    model.GetDayId(slot.DayIndex),
                    SchedulingModel.ToTime(slot.StartMinute),
                    model.GetRoomId(room.Id),
                    ToCodes(violations)));
            }
        }

        return new PlacementOptionsResponse(cells);
    }

    // Mỗi mã một lần, theo thứ tự H1 → H5 (một ô có thể vi phạm H1 với nhiều phiên).
    private static List<string> ToCodes(IReadOnlyList<ConstraintViolation> violations)
    {
        var sortedCodes = new SortedSet<ConstraintCode>();
        foreach (var violation in violations)
        {
            sortedCodes.Add(violation.Code);
        }

        var codes = new List<string>();
        foreach (var code in sortedCodes)
        {
            codes.Add(code.ToString());
        }

        return codes;
    }
}
