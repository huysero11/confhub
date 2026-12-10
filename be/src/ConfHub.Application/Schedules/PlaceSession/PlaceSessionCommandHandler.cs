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
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace ConfHub.Application.Schedules.PlaceSession;

public sealed class PlaceSessionCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<ScheduleVersion> versionRepository,
    SchedulingInputLoader inputLoader,
    ScheduleVersionDetailBuilder detailBuilder,
    VenueClock venueClock) : IRequestHandler<PlaceSessionCommand, ScheduleVersionDetailResponse>
{
    public async Task<ScheduleVersionDetailResponse> Handle(PlaceSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceWithDaysByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var version = await versionRepository.FirstOrDefaultAsync(
            new ScheduleVersionWithItemsByIdSpec(request.VersionId), cancellationToken);
        version = ScheduleVersionAccess.EnsureInConference(version, conference.Id, request.VersionId);
        var nowUtc = venueClock.UtcNow;
        version.EnsureEditable(nowUtc);

        var input = await inputLoader.LoadAsync(conference, cancellationToken);
        var session = input.FindSession(request.SessionId)
            ?? throw new NotFoundException(nameof(Session), request.SessionId);

        // ---------- KIỂM VỊ TRÍ VẼ ĐƯỢC TRÊN LƯỚI (BR70) ----------
        var day = input.FindDay(request.DayId) ?? throw CreateValidationException(
            "DayId", ScheduleErrorCodes.DayNotInConference, "The day does not belong to this conference.");
        if (input.FindRoom(request.RoomId) is null)
        {
            throw CreateValidationException(
                "RoomId", ScheduleErrorCodes.RoomNotInConference, "The room does not belong to this conference.");
        }

        // Giờ bắt đầu phải là một mốc của ngày (bội số 15 phút, trong giờ ngày, không nằm trong khung nghỉ) và phiên
        // phải kết thúc trước giờ đóng ngày. Vắt qua khung nghỉ thì vẫn lưu — kiểm lại sẽ báo H5.
        var model = SchedulingModel.Build(input);
        var endTime = request.StartTime.ToTimeSpan() + TimeSpan.FromMinutes(session.DurationMinutes);
        if (model.FindSlotIndex(day.Id, request.StartTime) is null || endTime > day.Hours.End.ToTimeSpan())
        {
            throw CreateValidationException(
                "StartTime", ScheduleErrorCodes.PlacementOutsideDay, "The session does not fit in the day at this time.");
        }

        // ---------- LƯU, KỂ CẢ VỊ TRÍ VI PHẠM (Huy chốt 2026-12-03) ----------
        version.PlaceSession(session.Id, day.Id, request.StartTime, request.RoomId);
        version.UpdateScore(ScheduleEvaluator.Evaluate(model, version.Items, version.Weights).ToScore());
        await versionRepository.SaveChangesAsync(cancellationToken);

        return await detailBuilder.BuildAsync(conference, version, nowUtc, input, cancellationToken);
    }

    // Lỗi 400 theo trường như TrackNotInConference của G3: giao diện gắn lỗi vào đúng ô chọn.
    private static ValidationException CreateValidationException(string propertyName, string errorCode, string message)
    {
        var failures = new List<ValidationFailure>
        {
            new(propertyName, message) { ErrorCode = errorCode }
        };
        return new ValidationException(failures);
    }
}
