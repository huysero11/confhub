using ConfHub.Application.Common.Exceptions;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.TicketTypes;

public static class TicketTypeAccess
{
    // Loại vé của hội nghị khác trả cùng 404 như loại vé không tồn tại (BR16).
    public static TicketType EnsureInConference(TicketType? ticketType, Guid conferenceId, Guid ticketTypeId)
    {
        if (ticketType is null || ticketType.ConferenceId != conferenceId)
        {
            throw new NotFoundException(nameof(TicketType), ticketTypeId);
        }

        return ticketType;
    }
}
