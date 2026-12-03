using MediatR;

namespace ConfHub.Application.Registrations.GetMyRegistrations;

public sealed record GetMyRegistrationsQuery : IRequest<List<MyRegistrationListItemResponse>>;
