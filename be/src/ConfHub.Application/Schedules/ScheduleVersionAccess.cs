using ConfHub.Application.Common.Exceptions;
using ConfHub.Domain.Schedules;

namespace ConfHub.Application.Schedules;

public static class ScheduleVersionAccess
{
    // Bản của hội nghị khác trả 404 như bản không tồn tại: không lộ Id bản lịch của BTC khác.
    public static ScheduleVersion EnsureInConference(ScheduleVersion? version, Guid conferenceId, Guid versionId)
    {
        if (version is null || version.ConferenceId != conferenceId)
        {
            throw new NotFoundException(nameof(ScheduleVersion), versionId);
        }

        return version;
    }
}
