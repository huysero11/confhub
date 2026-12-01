using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.TicketTypes.UpdateTicketType;

public sealed class UpdateTicketTypeCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<TicketType> ticketTypeRepository) : IRequestHandler<UpdateTicketTypeCommand>
{
    public async Task Handle(UpdateTicketTypeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        var ticketType = await ticketTypeRepository.GetByIdAsync(request.TicketTypeId, cancellationToken);
        ticketType = TicketTypeAccess.EnsureInConference(ticketType, conference.Id, request.TicketTypeId);

        var existingTicketType = await ticketTypeRepository.FirstOrDefaultAsync(
            new TicketTypeByNameSpec(conference.Id, request.NameVi.Trim()), cancellationToken);
        if (existingTicketType is not null && existingTicketType.Id != ticketType.Id)
        {
            throw new ConflictException(RegistrationErrorCodes.TicketTypeNameTaken, "The name is already in use.");
        }

        ticketType.Update(request.NameVi, request.NameEn, request.Price, request.Quota);

        await ticketTypeRepository.SaveChangesAsync(cancellationToken);
    }
}
