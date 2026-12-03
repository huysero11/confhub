using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.TicketTypes.GetTicketTypes;

public sealed class GetTicketTypesQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<TicketType> ticketTypeRepository,
    IReadRepository<Registration> registrationRepository) : IRequestHandler<GetTicketTypesQuery, List<TicketTypeResponse>>
{
    public async Task<List<TicketTypeResponse>> Handle(GetTicketTypesQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var ticketTypes = await ticketTypeRepository.ListAsync(new TicketTypesByConferenceSpec(conference.Id), cancellationToken);
        var counts = await RegistrationCounts.LoadByTicketTypeAsync(registrationRepository, conference.Id, cancellationToken);

        for (var i = 0; i < ticketTypes.Count; i++)
        {
            if (counts.TryGetValue(ticketTypes[i].Id, out var count))
            {
                ticketTypes[i] = ticketTypes[i] with
                {
                    RegistrationCount = count.RegistrationCount,
                    WaitlistCount = count.WaitlistCount
                };
            }
        }

        return ticketTypes;
    }
}
