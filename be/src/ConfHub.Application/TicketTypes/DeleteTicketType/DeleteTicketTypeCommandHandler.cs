using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.TicketTypes.DeleteTicketType;

public sealed class DeleteTicketTypeCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<TicketType> ticketTypeRepository,
    IReadRepository<Registration> registrationRepository) : IRequestHandler<DeleteTicketTypeCommand>
{
    public async Task Handle(DeleteTicketTypeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var ticketType = await ticketTypeRepository.GetByIdAsync(request.TicketTypeId, cancellationToken);
        ticketType = TicketTypeAccess.EnsureInConference(ticketType, conference.Id, request.TicketTypeId);

        // BR44: loại vé đã có người đăng ký (mọi trạng thái) thì không xóa.
        var registrationCount = await registrationRepository.CountAsync(
            new RegistrationsByTicketTypeSpec(ticketType.Id), cancellationToken);
        if (registrationCount > 0)
        {
            throw new ConflictException(RegistrationErrorCodes.TicketTypeInUse, "The ticket type already has registrations.");
        }

        // BR44: đã mở đăng ký mà xóa hết loại vé thì không ai đăng ký được nữa.
        if (conference.Status != ConferenceStatus.Draft)
        {
            var ticketTypeCount = await ticketTypeRepository.CountAsync(
                new TicketTypesByConferenceSpec(conference.Id), cancellationToken);
            if (ticketTypeCount <= 1)
            {
                throw new DomainException(RegistrationErrorCodes.NoTicketTypes, "An open conference needs at least one ticket type.");
            }
        }

        await ticketTypeRepository.DeleteAsync(ticketType, cancellationToken);
    }
}
