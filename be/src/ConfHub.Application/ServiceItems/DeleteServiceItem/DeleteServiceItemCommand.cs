using MediatR;

namespace ConfHub.Application.ServiceItems.DeleteServiceItem;

public sealed record DeleteServiceItemCommand(Guid ConferenceId, Guid ServiceItemId) : IRequest;
