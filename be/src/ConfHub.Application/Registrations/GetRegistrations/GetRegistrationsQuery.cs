using MediatR;

namespace ConfHub.Application.Registrations.GetRegistrations;

// Status: tên trạng thái hoặc "All"; null = "Pending" (tab mặc định "Chờ duyệt").
public sealed record GetRegistrationsQuery(Guid ConferenceId,
    string? Status,
    Guid? TicketTypeId,
    string? Q,
    int Page) : IRequest<RegistrationPageResponse>;
