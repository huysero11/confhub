using MediatR;

namespace ConfHub.Application.Conferences.OpenRegistration;

public sealed record OpenRegistrationCommand(Guid ConferenceId,
    DateTimeOffset RegistrationCloseAt) : IRequest<RegistrationStateResponse>;
