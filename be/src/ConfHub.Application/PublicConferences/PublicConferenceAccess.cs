using ConfHub.Application.Common.Exceptions;
using ConfHub.Domain.Conferences;

namespace ConfHub.Application.PublicConferences;

public static class PublicConferenceAccess
{
    // BR41: hội nghị Nháp chưa công khai, trả cùng 404 như hội nghị không tồn tại (kể cả với chính BTC).
    public static Conference EnsurePublic(Conference? conference, Guid conferenceId)
    {
        if (conference is null || conference.Status == ConferenceStatus.Draft)
        {
            throw new NotFoundException(nameof(Conference), conferenceId);
        }

        return conference;
    }
}
