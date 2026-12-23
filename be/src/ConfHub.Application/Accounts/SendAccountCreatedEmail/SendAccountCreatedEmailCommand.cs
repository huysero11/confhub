using MediatR;

namespace ConfHub.Application.Accounts.SendAccountCreatedEmail;

public sealed record SendAccountCreatedEmailCommand(Guid UserId) : IRequest;
