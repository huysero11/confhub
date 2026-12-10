using ConfHub.Application.Common;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.TicketTypes.CreateTicketType;

public sealed class CreateTicketTypeCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<TicketType> ticketTypeRepository) : IRequestHandler<CreateTicketTypeCommand, CreatedIdResponse>
{
    public async Task<CreatedIdResponse> Handle(CreateTicketTypeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var existingTicketType = await ticketTypeRepository.FirstOrDefaultAsync(
            new TicketTypeByNameSpec(conference.Id, request.NameVi.Trim()), cancellationToken);
        if (existingTicketType is not null)
        {
            throw new ConflictException(RegistrationErrorCodes.TicketTypeNameTaken, "The name is already in use.");
        }

        var ticketTypeCount = await ticketTypeRepository.CountAsync(
            new TicketTypesByConferenceSpec(conference.Id), cancellationToken);
        if (ticketTypeCount >= TicketType.MaxPerConference)
        {
            throw new DomainException(RegistrationErrorCodes.TooManyTicketTypes, "A conference can have at most 10 ticket types.");
        }

        var ticketType = TicketType.Create(conference.Id, request.NameVi, request.NameEn, request.Price, request.Quota);

        await ticketTypeRepository.AddAsync(ticketType, cancellationToken);
        return new CreatedIdResponse(ticketType.Id);
    }
}
