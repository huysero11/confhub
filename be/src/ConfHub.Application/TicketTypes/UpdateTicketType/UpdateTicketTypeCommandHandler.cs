using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Application.TicketTypes.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.TicketTypes.UpdateTicketType;

public sealed class UpdateTicketTypeCommandHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IRepository<TicketType> ticketTypeRepository,
    IReadRepository<Registration> registrationRepository,
    WaitlistPromoter waitlistPromoter) : IRequestHandler<UpdateTicketTypeCommand, TicketTypeUpdateResponse>
{
    public async Task<TicketTypeUpdateResponse> Handle(UpdateTicketTypeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);
        conference.EnsureNotFinished();

        var ticketType = await ticketTypeRepository.GetByIdAsync(request.TicketTypeId, cancellationToken);
        ticketType = TicketTypeAccess.EnsureInConference(ticketType, conference.Id, request.TicketTypeId);

        var existingTicketType = await ticketTypeRepository.FirstOrDefaultAsync(
            new TicketTypeByNameSpec(conference.Id, request.NameVi.Trim()), cancellationToken);
        if (existingTicketType is not null && existingTicketType.Id != ticketType.Id)
        {
            throw new ConflictException(RegistrationErrorCodes.TicketTypeNameTaken, "The name is already in use.");
        }

        // BR44: người đã đăng ký giữ đúng giá họ đã thấy.
        var registrationCount = await registrationRepository.CountAsync(
            new RegistrationsByTicketTypeSpec(ticketType.Id), cancellationToken);
        if (registrationCount > 0 && request.Price != ticketType.Price)
        {
            throw new ConflictException(RegistrationErrorCodes.TicketTypeInUse, "The price cannot change after people have registered.");
        }

        var oldQuota = ticketType.Quota;
        ticketType.Update(request.NameVi, request.NameEn, request.Price, request.Quota);

        // BR51: số vé tăng → có chỗ trống → đôn người chờ; lưu chung một lần với loại vé.
        var promotedCount = 0;
        if (ticketType.Quota > oldQuota)
        {
            promotedCount = await waitlistPromoter.PromoteAsync(conference, ticketType, cancellationToken);
        }

        await ticketTypeRepository.SaveChangesAsync(cancellationToken);

        return new TicketTypeUpdateResponse(promotedCount);
    }
}
