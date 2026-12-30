using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using FluentValidation;
using FluentValidation.Results;

namespace ConfHub.Application.Registrations;

public static class RegistrationAccess
{
    // Đăng ký của người gọi trong hội nghị (kèm phiên quan tâm); không có → 404.
    public static async Task<Registration> FindMineAsync(
        IRepository<Registration> registrationRepository,
        Guid conferenceId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var registration = await registrationRepository.FirstOrDefaultAsync(
            new RegistrationByUserSpec(conferenceId, userId), cancellationToken);
        return registration ?? throw new NotFoundException(nameof(Registration), conferenceId);
    }

    // BR53–BR55: đăng ký mới, sửa chế độ ăn, sửa phiên quan tâm chỉ khi hội nghị đang nhận đăng ký.
    public static void EnsureAcceptingRegistrations(Conference conference, DateTime nowUtc)
    {
        if (!conference.IsAcceptingRegistrations(nowUtc))
        {
            throw new DomainException(RegistrationErrorCodes.RegistrationNotOpen, "The conference is not accepting registrations.");
        }
    }

    // BR55 + BR76: phiên quan tâm sửa được khi đang nhận đăng ký, khóa từ lúc đóng tới lúc công bố (giữ đầu vào W ổn
    // định cho thuật toán), công bố xong mở lại để người tham dự bỏ bớt phiên trùng giờ. Đã kết thúc thì không.
    public static bool CanEditInterests(Conference conference, DateTime nowUtc)
    {
        var status = conference.GetStatus(nowUtc);
        return status == ConferenceStatus.RegistrationOpen || status == ConferenceStatus.Scheduled;
    }

    public static void EnsureCanEditInterests(Conference conference, DateTime nowUtc)
    {
        if (!CanEditInterests(conference, nowUtc))
        {
            throw new DomainException(RegistrationErrorCodes.RegistrationNotOpen, "Session interests cannot be changed now.");
        }
    }

    // BR57: BTC duyệt / từ chối khi đang mở, đã đóng đăng ký hoặc đã công bố lịch (BR76 — G5 chốt), tới khi kết thúc.
    public static void EnsureCanReview(Conference conference, DateTime nowUtc)
    {
        var status = conference.GetStatus(nowUtc);
        if (status != ConferenceStatus.RegistrationOpen
            && status != ConferenceStatus.RegistrationClosed
            && status != ConferenceStatus.Scheduled)
        {
            throw new DomainException(RegistrationErrorCodes.InvalidConferenceStatus, "Registrations cannot be reviewed in this conference status.");
        }
    }

    // UC12 E5: phiên của hội nghị khác là lỗi dữ liệu nhập (400), như track ở G3.
    public static async Task EnsureSessionsInConferenceAsync(
        IReadRepository<Session> sessionRepository,
        Guid conferenceId,
        List<Guid> sessionIds,
        CancellationToken cancellationToken)
    {
        if (sessionIds.Count == 0)
        {
            return;
        }

        var conferenceSessionIds = await sessionRepository.ListAsync(
            new SessionIdsByConferenceSpec(conferenceId), cancellationToken);
        var knownSessionIds = new HashSet<Guid>(conferenceSessionIds);
        foreach (var sessionId in sessionIds)
        {
            if (!knownSessionIds.Contains(sessionId))
            {
                throw CreateValidationException("SessionIds", RegistrationErrorCodes.SessionNotInConference, "A session does not belong to this conference.");
            }
        }
    }

    // BR95: chỉ chọn được khung nghỉ của hội nghị này và đang là "tự chọn"; khung khác là lỗi dữ liệu nhập (400).
    // Cần conference đã nạp ngày + khung nghỉ.
    public static void EnsureBreaksSelectable(Conference conference, List<Guid> breakIds, string propertyName)
    {
        var selectableBreakIds = conference.GetSelectableBreakIds();
        foreach (var breakId in breakIds)
        {
            if (!selectableBreakIds.Contains(breakId))
            {
                throw CreateValidationException(propertyName, ServiceErrorCodes.BreakNotSelectable, "This break has no optional meal.");
            }
        }
    }

    public static ValidationException CreateValidationException(string propertyName, string errorCode, string message)
    {
        var failures = new List<ValidationFailure>
        {
            new(propertyName, message) { ErrorCode = errorCode }
        };
        return new ValidationException(failures);
    }
}
